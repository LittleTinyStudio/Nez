using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.PhysicsShapes;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class Hero : IDisposable
	{
		readonly NinjaAdventureScene _scene;
		readonly HeroDefinition _definition;
		readonly SpriteAnimator _animator;
		readonly SpriteMime _shadow;
		readonly SpriteAtlas _atlas;
		readonly Material _material;
		readonly Box _hitbox = new Box(1, 1);
		readonly HashSet<INinjaDamageTarget> _hits = new HashSet<INinjaDamageTarget>();
		HeroAttackDefinition _attack;
		Vector2 _pendingArrow;
		int _weaponIndex;
		int _requestedWeaponIndex;
		int _nextAttackIndex;

		public string Name => _definition.Name;
		public string WeaponName => _definition.Weapons[_weaponIndex].Name;
		public event Action WeaponChanged;

		public Hero(NinjaAdventureScene scene, SpriteAnimator animator, SpriteMime shadow, string configurationPath)
		{
			_scene = scene;
			_animator = animator;
			_shadow = shadow;
			_definition = HeroDefinition.Load(scene.Content, configurationPath);
			_atlas = _definition.CreateAtlas();
			_material = new Material(new BlendState
			{
				ColorSourceBlend = Blend.SourceAlpha,
				ColorDestinationBlend = Blend.InverseSourceAlpha,
				AlphaSourceBlend = Blend.One,
				AlphaDestinationBlend = Blend.InverseSourceAlpha
			});
			_animator.AddAnimationsFromAtlas(_atlas);
		}

		public bool IsPlayingAction => _animator.IsRunning && _animator.CurrentLoopMode == SpriteAnimator.LoopMode.ClampForever;
		public bool LocksMovement => IsPlayingAction && _attack?.LocksMovement == true;

		public void ToggleWeapon() => _requestedWeaponIndex = (_requestedWeaponIndex + 1) % _definition.Weapons.Length;

		public void Activate(float facingX)
		{
			_animator.Material = _material;
			Face(facingX < 0 ? -1 : 1);
			_animator.Play(_definition.Idle);
		}

		public void Deactivate()
		{
			_pendingArrow = Vector2.Zero;
			_attack = null;
			_requestedWeaponIndex = _weaponIndex;
			_nextAttackIndex = 0;
			_animator.Material = Material.DefaultMaterial;
			_animator.FlipX = false;
			_animator.LocalOffset = _shadow.LocalOffset = Vector2.Zero;
		}

		public void PlayDamage(bool dead)
		{
			_pendingArrow = Vector2.Zero;
			_attack = null;
			_animator.Play(dead ? _definition.Death : _definition.Hurt, SpriteAnimator.LoopMode.ClampForever);
		}

		public void Update(Vector2 movement, Vector2 aim)
		{
			if (IsPlayingAction)
			{
				ApplyAttackFrame();
				return;
			}

			_attack = null;
			if (_weaponIndex != _requestedWeaponIndex)
			{
				_weaponIndex = _requestedWeaponIndex;
				_nextAttackIndex = 0;
				WeaponChanged?.Invoke();
			}

			if (aim != Vector2.Zero)
			{
				Face(aim.X);
				var attacks = _definition.Weapons[_weaponIndex].Attacks;
				_attack = attacks[_nextAttackIndex];
				_nextAttackIndex = (_nextAttackIndex + 1) % attacks.Length;
				_hits.Clear();
				_pendingArrow = _attack.Arrow == null ? Vector2.Zero : Vector2.Normalize(aim);
				_animator.Play(_attack.Animation, SpriteAnimator.LoopMode.ClampForever);
				ApplyAttackFrame();
				return;
			}

			Face(movement.X);
			var animation = movement == Vector2.Zero ? _definition.Idle : _definition.Walk;
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
		}

		void ApplyAttackFrame()
		{
			if (_attack == null)
				return;

			var arrow = _attack.Arrow;
			if (arrow != null && _pendingArrow != Vector2.Zero && _animator.CurrentFrame >= arrow.Frame)
			{
				var nockOffset = new Vector2(arrow.NockX, arrow.NockY) - _animator.Origin;
				if (_animator.FlipX)
					nockOffset.X = -nockOffset.X;
				var nock = _animator.Entity.Position + _animator.LocalOffset + nockOffset;
				_scene.FireArrow(nock, _pendingArrow);
				_pendingArrow = Vector2.Zero;
			}

			foreach (var zone in _attack.DamageZones)
				if (zone.IsActive(_animator.CurrentFrame))
					HitTargets(zone.ToWorld(_animator.Entity.Position, _animator.FlipX), _attack.Damage);
		}

		public void DebugRender(Batcher batcher)
		{
			if (!IsPlayingAction || _attack == null)
				return;
			foreach (var zone in _attack.DamageZones)
				if (zone.IsActive(_animator.CurrentFrame))
					batcher.DrawHollowRect(zone.ToWorld(_animator.Entity.Position, _animator.FlipX), Color.Gold);
		}

		void HitTargets(RectangleF reach, int damage)
		{
			var position = _animator.Entity.Position;
			_hitbox.UpdateBox(reach.Width, reach.Height);
			_hitbox.Bounds = reach;
			_hitbox.Position = reach.Center;
			foreach (var collider in Physics.BoxcastBroadphase(reach, NinjaAdventureScene.TargetMask))
			{
				if (collider.Enabled && collider.Entity.TryGetComponent<INinjaDamageTarget>(out var target)
					&& !_hits.Contains(target) && _hitbox.Overlaps(collider.Shape)
					&& Physics.Linecast(position, collider.Bounds.Center, NinjaAdventureScene.TerrainMask).Collider == null)
				{
					_hits.Add(target);
					target.TakeHit(damage);
				}
			}
		}

		void Face(float x)
		{
			if (x == 0)
				return;
			_animator.FlipX = x < 0;
			// Align the body in the 32x32 frame with the player collider on either facing.
			_animator.LocalOffset = _shadow.LocalOffset = new Vector2(x < 0 ? -_definition.SpriteOffsetX : _definition.SpriteOffsetX, 0);
		}

		public void Dispose()
		{
			((IDisposable)_atlas).Dispose();
			_material.Dispose();
		}
	}
}
