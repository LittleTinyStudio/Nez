using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Aseprite;
using Nez.PhysicsShapes;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class Soldier : IDisposable
	{
		const string Idle = "Idle";
		const string Walk = "Walk";
		const string BowAttack = "Attack03";
		const string SwordAttack = "Attack01";
		const int BowReleaseFrame = 7;
		// Cover the visible forward slash with a small margin while keeping the hitbox on the facing side.
		static readonly RectangleF SwordReach = new RectangleF(2, -8, 20, 22);
		// Nock position in the last drawn-bow frame, in unflipped 32x32 sprite coordinates.
		static readonly Vector2 BowNock = new Vector2(10.5f, 19.5f);

		readonly NinjaAdventureScene _scene;
		readonly SpriteAnimator _animator;
		readonly SpriteMime _shadow;
		readonly SpriteAtlas _atlas;
		readonly Material _material;
		readonly Box _swordHitbox = new Box(SwordReach.Width, SwordReach.Height);
		readonly HashSet<INinjaDamageTarget> _swordHits = new HashSet<INinjaDamageTarget>();
		Vector2 _pendingArrow;
		Weapon _weapon;
		Weapon _requestedWeapon;

		enum Weapon { Bow, Sword }

		public string WeaponName => _weapon.ToString();
		public event Action WeaponChanged;

		public Soldier(NinjaAdventureScene scene, SpriteAnimator animator, SpriteMime shadow)
		{
			_scene = scene;
			_animator = animator;
			_shadow = shadow;
			// Keep the sword slash. Suppress the baked horizontal bow streak because the arrow can aim in any direction.
			var aseprite = AsepriteFileLoader.Load(Nez.Content.NinjaAdventure.Soldier);
			var bowTag = aseprite.Tags.Find(tag => tag.Name == BowAttack);
			for (var frame = bowTag.From; frame <= bowTag.To; frame++)
				aseprite.Frames[frame].Cels.RemoveAll(cel => cel.Layer.Name == "fx");
			_atlas = aseprite.ToSpriteAtlas();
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
		public bool IsAttacking => IsPlayingAction
			&& (_animator.IsAnimationActive(BowAttack) || _animator.IsAnimationActive(SwordAttack));

		public void ToggleWeapon() => _requestedWeapon = _requestedWeapon == Weapon.Bow ? Weapon.Sword : Weapon.Bow;

		public void Activate(float facingX)
		{
			_animator.Material = _material;
			Face(facingX < 0 ? -1 : 1);
			_animator.Play(Idle);
		}

		public void Deactivate()
		{
			_pendingArrow = Vector2.Zero;
			_requestedWeapon = _weapon;
			_animator.Material = Material.DefaultMaterial;
			_animator.FlipX = false;
			_animator.LocalOffset = _shadow.LocalOffset = Vector2.Zero;
		}

		public void PlayDamage(bool dead)
		{
			_pendingArrow = Vector2.Zero;
			_animator.Play(dead ? "Death" : "Hurt", SpriteAnimator.LoopMode.ClampForever);
		}

		public void Update(Vector2 movement, Vector2 aim)
		{
			if (_pendingArrow != Vector2.Zero && _animator.CurrentFrame >= BowReleaseFrame)
			{
				var nockOffset = BowNock - _animator.Origin;
				if (_animator.FlipX)
					nockOffset.X = -nockOffset.X;
				var nock = _animator.Entity.Position + _animator.LocalOffset + nockOffset;
				_scene.FireArrow(nock, _pendingArrow);
				_pendingArrow = Vector2.Zero;
			}

			if (IsPlayingAction)
			{
				if (TryGetSwordZone(out var reach))
					HitWithSword(reach);
				return;
			}

			if (_weapon != _requestedWeapon)
			{
				_weapon = _requestedWeapon;
				WeaponChanged?.Invoke();
			}

			if (aim != Vector2.Zero)
			{
				Face(aim.X);
				if (_weapon == Weapon.Bow)
				{
					_pendingArrow = Vector2.Normalize(aim);
					_animator.Play(BowAttack, SpriteAnimator.LoopMode.ClampForever);
				}
				else
				{
					_swordHits.Clear();
					_animator.Play(SwordAttack, SpriteAnimator.LoopMode.ClampForever);
				}
				return;
			}

			Face(movement.X);
			var animation = movement == Vector2.Zero ? Idle : Walk;
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
		}

		public bool TryGetSwordZone(out RectangleF reach)
		{
			reach = default;
			// The slash is visible on frames 3–4 of Attack01.
			if (!_animator.IsRunning || !_animator.IsAnimationActive(SwordAttack) || _animator.CurrentFrame is not (3 or 4))
				return false;
			reach = SwordReach;
			if (_animator.FlipX)
				reach.X = -reach.Right;
			reach.Location += _animator.Entity.Position;
			return true;
		}

		void HitWithSword(RectangleF reach)
		{
			var position = _animator.Entity.Position;
			_swordHitbox.Bounds = reach;
			_swordHitbox.Position = reach.Center;
			foreach (var collider in Physics.BoxcastBroadphase(reach, NinjaAdventureScene.TargetMask))
			{
				if (collider.Enabled && collider.Entity.TryGetComponent<INinjaDamageTarget>(out var target)
					&& !_swordHits.Contains(target) && _swordHitbox.Overlaps(collider.Shape)
					&& Physics.Linecast(position, collider.Bounds.Center, NinjaAdventureScene.TerrainMask).Collider == null)
				{
					_swordHits.Add(target);
					target.TakeHit(1);
				}
			}
		}

		void Face(float x)
		{
			if (x == 0)
				return;
			_animator.FlipX = x < 0;
			// Align the body in the 32x32 frame with the player collider on either facing.
			_animator.LocalOffset = _shadow.LocalOffset = new Vector2(x < 0 ? -6 : 6, 0);
		}

		public void Dispose()
		{
			((IDisposable)_atlas).Dispose();
			_material.Dispose();
		}
	}
}
