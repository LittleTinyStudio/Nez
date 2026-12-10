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
		readonly bool _preview;
		readonly Box _hitbox = new Box(1, 1);
		readonly HashSet<INinjaDamageTarget> _hits = new HashSet<INinjaDamageTarget>();
		HeroAttackDefinition _attack;
		HeroEffectRenderer _effectRenderer;
		bool _appliedHeal;
		Vector2 _pendingProjectile;
		int _weaponIndex;
		int _requestedWeaponIndex;
		int _nextAttackIndex;
		bool _animationsRegistered;

		public string Name => _definition.Name;
		public string WeaponName => _definition.Weapons[_weaponIndex].Name;
		public int FrameWidth => _atlas.Sprites[0].SourceRect.Width;
		public event Action WeaponChanged;

		public Hero(NinjaAdventureScene scene, SpriteAnimator animator, SpriteMime shadow, string configurationPath)
			: this(scene, animator, HeroDefinition.Load(scene.Content, configurationPath), shadow)
		{
		}

		public Hero(NinjaAdventureScene scene, SpriteAnimator animator, HeroDefinition definition, SpriteMime shadow = null, bool preview = false)
		{
			_scene = scene;
			_animator = animator;
			_shadow = shadow;
			_definition = definition;
			_preview = preview;
			_atlas = _definition.CreateAtlas(keepAttackEffects: preview);
			_material = new Material(new BlendState
			{
				ColorSourceBlend = Blend.SourceAlpha,
				ColorDestinationBlend = Blend.InverseSourceAlpha,
				AlphaSourceBlend = Blend.One,
				AlphaDestinationBlend = Blend.InverseSourceAlpha
			});
		}

		public bool IsPlayingAction => _animator.IsRunning && _animator.CurrentLoopMode == SpriteAnimator.LoopMode.ClampForever;
		public bool LocksMovement => IsPlayingAction && _attack?.LocksMovement == true;

		public void ToggleWeapon() => _requestedWeaponIndex = (_requestedWeaponIndex + 1) % _definition.Weapons.Length;

		public void Activate(float facingX)
		{
			if (!_animationsRegistered)
			{
				_animator.AddAnimationsFromAtlas(_atlas);
				_animationsRegistered = true;
			}
			_animator.Material = _material;
			Face(facingX < 0 ? -1 : 1);
			_animator.Play(_definition.Idle);
		}

		public void Deactivate()
		{
			ClearEffect();
			_pendingProjectile = Vector2.Zero;
			_attack = null;
			_requestedWeaponIndex = _weaponIndex;
			_nextAttackIndex = 0;
			_animator.Material = Material.DefaultMaterial;
			_animator.FlipX = false;
			_animator.LocalOffset = Vector2.Zero;
			if (_shadow != null)
				_shadow.LocalOffset = Vector2.Zero;
		}

		public void PlayDamage(bool dead)
		{
			ClearEffect();
			_pendingProjectile = Vector2.Zero;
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
			ClearEffect();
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
				_appliedHeal = false;
				_pendingProjectile = _preview || _attack.Release == null ? Vector2.Zero : Vector2.Normalize(aim);
				_animator.Play(_attack.Animation, SpriteAnimator.LoopMode.ClampForever);
				if (_attack.Effect != null)
				{
					_effectRenderer ??= _animator.Entity.GetComponent<HeroEffectRenderer>()
						?? _animator.Entity.AddComponent(new HeroEffectRenderer());
					_effectRenderer.Show(_animator, _attack.Effect);
				}
				ApplyAttackFrame();
				return;
			}

			Face(movement.X);
			var animation = movement == Vector2.Zero ? _definition.Idle : _definition.Walk;
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
		}

		void ClearEffect()
		{
			if (_effectRenderer != null)
				_effectRenderer.Enabled = false;
		}

		void ApplyAttackFrame()
		{
			if (_preview || _attack == null)
				return;

			var effect = _attack.Effect;
			if (!_appliedHeal && effect?.Heal > 0 && _animator.CurrentFrame >= effect.FirstFrame)
			{
				_animator.Entity.GetComponent<Ninja>()?.RestoreHealth(effect.Heal);
				_appliedHeal = true;
			}

			var release = _attack.Release;
			if (release != null && _pendingProjectile != Vector2.Zero && _animator.CurrentFrame >= release.Frame)
			{
				var nockOffset = new Vector2(release.NockX, release.NockY) - _animator.Origin;
				if (_animator.FlipX)
					nockOffset.X = -nockOffset.X;
				var nock = _animator.Entity.Position + _animator.LocalOffset + nockOffset;
				_scene.FireProjectile(nock, _pendingProjectile, release);
				_pendingProjectile = Vector2.Zero;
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
			// Mirror the configured sprite alignment with the hero's facing.
			var offset = _definition.SpriteOffsetX * _animator.Entity.Scale.X;
			_animator.LocalOffset = new Vector2(x < 0 ? -offset : offset, 0);
			if (_shadow != null)
				_shadow.LocalOffset = _animator.LocalOffset;
		}

		public void Dispose()
		{
			if (_animationsRegistered)
				foreach (var animation in _atlas.AnimationNames)
					_animator.Animations.Remove(animation);
			((IDisposable)_atlas).Dispose();
			_material.Dispose();
		}
	}
}
