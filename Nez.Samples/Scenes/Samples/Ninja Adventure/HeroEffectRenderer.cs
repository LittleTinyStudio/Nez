using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class HeroEffectRenderer : RenderableComponent
	{
		const int FrameSize = 100;
		SpriteAnimator _animator;
		HeroAttackEffect _effect;
		Texture2D _texture;

		public override RectangleF Bounds => new RectangleF(Entity.Position.X - FrameSize, Entity.Position.Y - FrameSize,
			FrameSize * 2, FrameSize * 2);

		public void Show(SpriteAnimator animator, HeroAttackEffect effect)
		{
			var texture = Entity.Scene.Content.LoadTexture(effect.Texture, premultiplyAlpha: true);
			if (texture.Height != FrameSize || texture.Width % FrameSize != 0)
				throw new InvalidDataException($"Effect '{effect.Texture}' requires a horizontal strip of 100x100 frames.");
			_animator = animator;
			_effect = effect;
			_texture = texture;
			RenderLayer = animator.RenderLayer - 1;
			Enabled = true;
		}

		public override void Render(Batcher batcher, Camera camera)
		{
			if (!_animator.IsRunning || _animator.CurrentLoopMode != SpriteAnimator.LoopMode.ClampForever)
				return;

			var frame = _animator.CurrentFrame - _effect.FirstFrame;
			if (frame < 0 || frame >= _texture.Width / FrameSize)
				return;

			var scale = Entity.Scale;
			var offset = new Vector2(_animator.FlipX ? -_effect.X : _effect.X, _effect.Y) * scale;
			batcher.Draw(_texture, Entity.Position + _animator.LocalOffset + offset,
				new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize), Color.White, 0,
				new Vector2(FrameSize / 2f), scale, _animator.SpriteEffects, LayerDepth);
		}
	}
}
