using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class Soldier : IDisposable
	{
		const string Idle = "Idle";
		const string Walk = "Walk";
		const string Bow = "Attack03";
		const int BowReleaseFrame = 7;
		// Nock position in the last drawn-bow frame, in unflipped 32x32 sprite coordinates.
		static readonly Vector2 BowNock = new Vector2(10.5f, 19.5f);

		readonly NinjaAdventureScene _scene;
		readonly SpriteAnimator _animator;
		readonly SpriteMime _shadow;
		readonly SpriteAtlas _atlas;
		readonly Material _material;
		Vector2 _pendingArrow;

		public Soldier(NinjaAdventureScene scene, SpriteAnimator animator, SpriteMime shadow)
		{
			_scene = scene;
			_animator = animator;
			_shadow = shadow;
			// The FX layer contains a right-facing release streak. The projectile supplies it in the aimed direction.
			_atlas = scene.Content.LoadAsepriteFile(Nez.Content.NinjaAdventure.Soldier)
				.ToSpriteAtlasFromLayers(new[] { "shadow", "body" });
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
		public bool IsShooting => IsPlayingAction && _animator.IsAnimationActive(Bow);

		public void Activate(float facingX)
		{
			_animator.Material = _material;
			Face(facingX < 0 ? -1 : 1);
			_animator.Play(Idle);
		}

		public void Deactivate()
		{
			_pendingArrow = Vector2.Zero;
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
				return;

			if (aim != Vector2.Zero)
			{
				Face(aim.X);
				_pendingArrow = Vector2.Normalize(aim);
				_animator.Play(Bow, SpriteAnimator.LoopMode.ClampForever);
				return;
			}

			Face(movement.X);
			var animation = movement == Vector2.Zero ? Idle : Walk;
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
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
