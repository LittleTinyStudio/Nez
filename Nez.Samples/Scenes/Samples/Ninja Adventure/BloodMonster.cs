using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class BloodMonster : Component, IUpdatable, INinjaShotTarget
	{
		const string Idle = "Idle";
		const string Walk = "Walk";
		const string AttackOne = "Attack01";
		const string AttackTwo = "Attack02";
		const string Hurt = "Hurt";
		const string Death = "Death";
		const float AggroDistance = 80f;
		const float MoveSpeed = 52f;
		const float AttackRecovery = 0.45f;

		// Bounds of the attack effects relative to the center of the right-facing sprite.
		static readonly RectangleF AttackOneZone = new RectangleF(7, -18, 16, 25);
		static readonly RectangleF AttackTwoZone = new RectangleF(5, -10, 27, 14);

		readonly Ninja _player;
		SpriteAtlas _atlas;
		Material _material;
		SpriteAnimator _animator;
		CircleCollider _collider;
		CircleCollider _playerCollider;
		Mover _mover;
		int _hitsRemaining = 3;
		float _attackCooldown;
		bool _useSecondAttack;
		bool _hitThisAttack;

		public BloodMonster(Ninja player)
		{
			_player = player;
			UpdateOrder = 1; // Test the same animation frame that will be drawn.
		}

		public override void OnAddedToEntity()
		{
			_playerCollider = _player.Entity.GetComponent<CircleCollider>();
			_atlas = Entity.Scene.Content.LoadAsepriteFile(Nez.Content.NinjaAdventure.BloodMonster).ToSpriteAtlas();
			// Aseprite's flattened pixels use straight alpha, including the shadow and attack effects.
			_material = new Material(new BlendState
			{
				ColorSourceBlend = Blend.SourceAlpha,
				ColorDestinationBlend = Blend.InverseSourceAlpha,
				AlphaSourceBlend = Blend.One,
				AlphaDestinationBlend = Blend.InverseSourceAlpha
			});
			_animator = Entity.AddComponent(new SpriteAnimator { Material = _material, FlipX = true });
			_animator.AddAnimationsFromAtlas(_atlas).Play(Idle);
			_collider = Entity.AddComponent(new CircleCollider(8));
			_collider.PhysicsLayer = NinjaAdventureScene.TargetMask;
			_collider.CollidesWithLayers = NinjaAdventureScene.TerrainMask | NinjaAdventureScene.TargetMask;
			_mover = Entity.AddComponent(new Mover());
		}

		public override void OnRemovedFromEntity()
		{
			((IDisposable)_atlas)?.Dispose();
			_material?.Dispose();
		}

		void IUpdatable.Update()
		{
			if (_hitsRemaining == 0)
			{
				if (_animator.AnimationState == SpriteAnimator.State.Completed)
					Entity.Destroy();
				return;
			}

			if (_animator.IsRunning && _animator.CurrentLoopMode == SpriteAnimator.LoopMode.ClampForever)
			{
				if (!_hitThisAttack && TryGetDamageZone(out var activeZone) && OverlapsPlayer(activeZone))
				{
					_hitThisAttack = true;
					_player.TakeDamage();
				}
				return;
			}

			_attackCooldown -= Time.DeltaTime;
			var toPlayer = _player.Entity.Position - Entity.Position;
			var distance = toPlayer.Length();
			if (_player.Health == 0 || distance > AggroDistance)
			{
				PlayLoop(Idle);
				return;
			}

			if (toPlayer.X != 0)
				_animator.FlipX = toPlayer.X < 0;

			var attackZone = _useSecondAttack ? AttackTwoZone : AttackOneZone;
			if (OverlapsPlayer(GetWorldZone(attackZone)))
			{
				if (_attackCooldown > 0)
				{
					PlayLoop(Idle);
					return;
				}

				_animator.Play(_useSecondAttack ? AttackTwo : AttackOne, SpriteAnimator.LoopMode.ClampForever);
				_useSecondAttack = !_useSecondAttack;
				_hitThisAttack = false;
				_attackCooldown = AttackRecovery;
				return;
			}

			PlayLoop(Walk);
			if (distance > 0)
			{
				var travel = Math.Min(MoveSpeed * Time.DeltaTime, distance);
				_mover.Move(toPlayer * (travel / distance), out _);
			}
		}

		public override void DebugRender(Batcher batcher)
		{
			if (TryGetDamageZone(out var zone))
				batcher.DrawHollowRect(zone, Color.OrangeRed);
		}

		bool TryGetDamageZone(out RectangleF zone)
		{
			if (_animator.IsRunning)
			{
				switch (_animator.CurrentAnimationName)
				{
					// Frame indices are relative to the animation tags in the Aseprite file.
					case AttackOne when _animator.CurrentFrame is >= 4 and <= 6:
						zone = GetWorldZone(AttackOneZone);
						return true;
					case AttackTwo when _animator.CurrentFrame is >= 5 and <= 6:
						zone = GetWorldZone(AttackTwoZone);
						return true;
				}
			}

			zone = default;
			return false;
		}

		RectangleF GetWorldZone(RectangleF zone)
		{
			if (_animator.FlipX)
				zone.X = -zone.Right;
			zone.Location += Entity.Position;
			return zone;
		}

		bool OverlapsPlayer(RectangleF zone)
		{
			if (_player.Health == 0 || !_playerCollider.Enabled)
				return false;

			var bounds = _playerCollider.Bounds;
			return Collisions.RectToCircle(zone, bounds.Center, bounds.Width * 0.5f);
		}

		void PlayLoop(string animation)
		{
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
		}

		void INinjaShotTarget.TakeProjectileHit(int damage)
		{
			if (_hitsRemaining == 0)
				return;

			_hitsRemaining = Math.Max(0, _hitsRemaining - damage);
			if (_hitsRemaining == 0)
				_collider.Enabled = false;

			_animator.Play(_hitsRemaining == 0 ? Death : Hurt, SpriteAnimator.LoopMode.ClampForever);
		}

	}
}
