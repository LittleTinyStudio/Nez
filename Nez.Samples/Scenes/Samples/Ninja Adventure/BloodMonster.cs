using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class BloodMonster : Component, IUpdatable, INinjaDamageTarget
	{
		readonly Ninja _player;
		HeroDefinition _definition;
		HeroEnemyDefinition _enemy;
		HeroAttackDefinition[] _attacks;
		HeroAttackDefinition _currentAttack;
		SpriteAtlas _atlas;
		Material _material;
		SpriteAnimator _animator;
		CircleCollider _collider;
		CircleCollider _playerCollider;
		Mover _mover;
		int _hitsRemaining;
		int _nextAttackIndex;
		float _attackCooldown;
		bool _hitThisAttack;

		public BloodMonster(Ninja player)
		{
			_player = player;
			UpdateOrder = 1; // Test the same animation frame that will be drawn.
		}

		public override void OnAddedToEntity()
		{
			_playerCollider = _player.Entity.GetComponent<CircleCollider>();
			_definition = HeroDefinition.Load(Entity.Scene.Content, Nez.Content.NinjaAdventure.BloodMonster);
			_enemy = _definition.Enemy;
			if (_enemy == null || _enemy.Health <= 0 || _enemy.ColliderRadius <= 0 || _enemy.AggroDistance <= 0
				|| _enemy.MoveSpeed < 0 || _enemy.AttackRecovery < 0)
				throw new InvalidDataException($"Hero '{_definition.Name}' has invalid enemy settings.");
			_atlas = _definition.CreateAtlas();
			_attacks = _definition.Weapons[0].Attacks;
			_hitsRemaining = _enemy.Health;
			// Aseprite's flattened pixels use straight alpha, including the shadow and attack effects.
			_material = new Material(new BlendState
			{
				ColorSourceBlend = Blend.SourceAlpha,
				ColorDestinationBlend = Blend.InverseSourceAlpha,
				AlphaSourceBlend = Blend.One,
				AlphaDestinationBlend = Blend.InverseSourceAlpha
			});
			_animator = Entity.AddComponent(new SpriteAnimator { Material = _material, FlipX = true });
			_animator.AddAnimationsFromAtlas(_atlas).Play(_definition.Idle);
			_collider = Entity.AddComponent(new CircleCollider(_enemy.ColliderRadius));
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
				if (!_hitThisAttack && _currentAttack != null && CanHitPlayer(_currentAttack, activeFramesOnly: true))
				{
					_hitThisAttack = true;
					_player.TakeDamage(_currentAttack.Damage);
				}
				return;
			}

			_currentAttack = null;
			_attackCooldown -= Time.DeltaTime;
			var toPlayer = _player.Entity.Position - Entity.Position;
			var distance = toPlayer.Length();
			if (_player.Health == 0 || distance > _enemy.AggroDistance)
			{
				PlayLoop(_definition.Idle);
				return;
			}

			if (toPlayer.X != 0)
				_animator.FlipX = toPlayer.X < 0;

			var attack = _attacks[_nextAttackIndex];
			if (CanHitPlayer(attack, activeFramesOnly: false))
			{
				if (_attackCooldown > 0)
				{
					PlayLoop(_definition.Idle);
					return;
				}

				_currentAttack = attack;
				_animator.Play(attack.Animation, SpriteAnimator.LoopMode.ClampForever);
				_nextAttackIndex = (_nextAttackIndex + 1) % _attacks.Length;
				_hitThisAttack = false;
				_attackCooldown = _enemy.AttackRecovery;
				return;
			}

			PlayLoop(_definition.Walk);
			if (distance > 0)
			{
				var travel = Math.Min(_enemy.MoveSpeed * Time.DeltaTime, distance);
				_mover.Move(toPlayer * (travel / distance), out _);
			}
		}

		public override void DebugRender(Batcher batcher)
		{
			if (_currentAttack == null || !_animator.IsRunning)
				return;
			foreach (var zone in _currentAttack.DamageZones)
				if (zone.IsActive(_animator.CurrentFrame))
					batcher.DrawHollowRect(zone.ToWorld(Entity.Position, _animator.FlipX), Color.OrangeRed);
		}

		bool CanHitPlayer(HeroAttackDefinition attack, bool activeFramesOnly)
		{
			if (_player.Health == 0 || !_playerCollider.Enabled)
				return false;

			var bounds = _playerCollider.Bounds;
			foreach (var zone in attack.DamageZones)
				if ((!activeFramesOnly || zone.IsActive(_animator.CurrentFrame))
					&& Collisions.RectToCircle(zone.ToWorld(Entity.Position, _animator.FlipX), bounds.Center, bounds.Width * 0.5f))
					return true;
			return false;
		}

		void PlayLoop(string animation)
		{
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
		}

		void INinjaDamageTarget.TakeHit(int damage)
		{
			if (_hitsRemaining == 0)
				return;

			_hitsRemaining = Math.Max(0, _hitsRemaining - damage);
			if (_hitsRemaining == 0)
				_collider.Enabled = false;

			_currentAttack = null;
			_animator.Play(_hitsRemaining == 0 ? _definition.Death : _definition.Hurt, SpriteAnimator.LoopMode.ClampForever);
		}

	}
}
