using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Sprites;

namespace Nez.Samples
{
	sealed class HeroGallery : RenderableComponent
	{
		const int Columns = 7;
		const int CellWidth = 56;
		const int CellHeight = 36;
		readonly string[] _names;
		readonly Vector2[] _nameSizes;
		readonly HeroGalleryActor[] _actors;
		IFont _labelFont;

		public override float Width => Columns * CellWidth;
		public override float Height => ((_names.Length + Columns - 1) / Columns) * CellHeight;

		HeroGallery(string[] names, HeroGalleryActor[] actors)
		{
			_names = names;
			_nameSizes = new Vector2[names.Length];
			_actors = actors;
			RenderLayer = 2;
		}

		public static HeroGallery AddToScene(NinjaAdventureScene scene, Vector2 origin)
		{
			var roster = HeroDefinition.LoadRoster(scene.Content);
			var names = new string[roster.Length];
			var actors = new HeroGalleryActor[roster.Length];
			for (var i = 0; i < names.Length; i++)
			{
				var hero = HeroDefinition.Load(scene.Content, roster[i]);
				names[i] = hero.Name;
				var position = origin + CellOffset(i) + new Vector2(CellWidth / 2, 17);
				actors[i] = scene.CreateEntity("gallery-" + hero.Name, position).AddComponent(new HeroGalleryActor(hero));
			}
			return scene.CreateEntity("hero-gallery", origin).AddComponent(new HeroGallery(names, actors));
		}

		public void ApplyInput(Vector2 movement, Vector2 aim, bool switchWeapon, float moveSpeed)
		{
			var travel = movement * moveSpeed * Time.DeltaTime;
			foreach (var actor in _actors)
				actor.ApplyInput(movement, aim, switchWeapon, travel);
		}

		static Vector2 CellOffset(int index) => new Vector2(index % Columns * CellWidth, index / Columns * CellHeight);

		public override void OnAddedToEntity()
		{
			_labelFont = Entity.Scene.Content.LoadBitmapFont(Nez.Content.NinjaAdventure.GalleryFont, premultiplyAlpha: true);
			for (var i = 0; i < _names.Length; i++)
				_nameSizes[i] = _labelFont.MeasureString(_names[i]);
		}

		public override void Render(Batcher batcher, Camera camera)
		{
			for (var i = 0; i < _names.Length; i++)
			{
				var position = Entity.Position + CellOffset(i);
				var cell = new RectangleF(position.X + 1, position.Y + 1, CellWidth - 2, CellHeight - 2);
				batcher.DrawRect(cell.X, cell.Y, cell.Width, cell.Height, new Color(39, 34, 46));
				batcher.DrawHollowRect(cell, new Color(111, 92, 110));
			}
		}

		public void RenderLabels(Camera camera, Rectangle destination, Point sourceSize)
		{
			if (_labelFont == null || !camera.Bounds.Intersects(Bounds))
				return;

			var sceneScale = new Vector2(destination.Width / (float)sourceSize.X, destination.Height / (float)sourceSize.Y);
			var viewportOffset = new Vector2(destination.X, destination.Y);
			var maxScale = Math.Max(1f, MathF.Floor(sceneScale.Y * 0.7f));
			var batcher = Graphics.Instance.Batcher;
			batcher.Begin(BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
				RasterizerState.CullNone, null);
			for (var i = 0; i < _names.Length; i++)
			{
				var size = _nameSizes[i];
				var fit = (CellWidth - 6) * sceneScale.X / size.X;
				var scale = Math.Min(maxScale, fit >= 1f ? MathF.Floor(fit) : fit);
				var label = Entity.Position + CellOffset(i) + new Vector2(CellWidth / 2, CellHeight - 3);
				var anchor = viewportOffset + camera.WorldToScreenPoint(label) * sceneScale;
				var position = anchor - size * scale * new Vector2(0.5f, 1);
				position = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
				if (position.X < destination.Left || position.Y < destination.Top
					|| position.X + size.X * scale > destination.Right || position.Y + size.Y * scale > destination.Bottom)
					continue;
				batcher.DrawString(_labelFont, _names[i], position, Color.White, 0, Vector2.Zero,
					new Vector2(scale), SpriteEffects.None, 0);
			}
			batcher.End();
		}
	}

	sealed class HeroGalleryActor : Component
	{
		static readonly Vector2 MovementLimits = new Vector2(9, 4);

		readonly HeroDefinition _definition;
		Hero _hero;
		Vector2 _home;

		public HeroGalleryActor(HeroDefinition definition) => _definition = definition;

		public override void OnAddedToEntity()
		{
			_home = Entity.Position;
			var animator = Entity.AddComponent(new SpriteAnimator { RenderLayer = 1 });
			_hero = new Hero((NinjaAdventureScene)Entity.Scene, animator, _definition, preview: true);
			Entity.Scale = new Vector2(_hero.FrameWidth > 32 ? 0.55f : 1.1f);
			_hero.Activate(1);
		}

		public void ApplyInput(Vector2 movement, Vector2 aim, bool switchWeapon, Vector2 travel)
		{
			if (_hero == null)
				return;
			if (switchWeapon)
				_hero.ToggleWeapon();
			_hero.Update(movement, aim);
			if (!_hero.LocksMovement && travel != Vector2.Zero)
				Entity.Position = Vector2.Clamp(Entity.Position + travel, _home - MovementLimits, _home + MovementLimits);
		}

		public override void OnRemovedFromEntity() => _hero?.Dispose();
	}
}
