using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Nez.Sprites;
using Nez.Textures;
using Nez.UI;


namespace Nez.Samples
{
	[SampleScene("Ninja Adventure", 10,
		"WASD / arrows / left stick: move. IJKL / right stick: aim and attack. Z / A: attack while facing.\nTab / Y: Ninja or hero. E / LB: next hero. Q / RB: switch hero weapon.\n1-5 / RB: select Ninja shot. Hold and release to use Burst. The gallery to the south mirrors your controls.")]
	public class NinjaAdventureScene : SampleScene
	{
		internal const int TerrainMask = 1 << 0;
		internal const int TargetMask = 1 << 2;
		const int PlayerMask = 1 << 1;
		Ninja _player;
		SpriteAnimation _shotAnimation;
		internal HeroGallery Gallery { get; private set; }

		public NinjaAdventureScene() : base(true, true)
		{
		}


		public override void Initialize()
		{
			base.Initialize();

			// setup a pixel perfect screen that fits our map
			SetDesignResolution(512, 256, SceneResolutionPolicy.ShowAllPixelPerfect);
			Screen.SetSize(512 * 3, 256 * 3);


			// load the TiledMap and display it with a TiledMapComponent
			var tiledEntity = CreateEntity("tiled-map-entity");
			var map = Content.LoadTiledMap(Nez.Content.NinjaAdventure.Map.Tilemap);
			var tiledMapRenderer = tiledEntity.AddComponent(new TiledMapRenderer(map, "collision"));
			tiledMapRenderer.SetLayersToRender(new[] { "tiles", "terrain", "details" });

			// render below/behind everything else. our player is at 0 and projectile is at 1.
			tiledMapRenderer.RenderLayer = 10;

			// render our above-details layer after the player so the player is occluded by it when walking behind things
			var tiledMapDetailsComp = tiledEntity.AddComponent(new TiledMapRenderer(map));
			tiledMapDetailsComp.SetLayerToRender("above-details");
			tiledMapDetailsComp.RenderLayer = -1;

			// the details layer will write to the stencil buffer so we can draw a shadow when the player is behind it. we need an AlphaTestEffect
			// here as well
			tiledMapDetailsComp.Material = Material.StencilWrite();
			tiledMapDetailsComp.Material.Effect = Content.LoadNezEffect<SpriteAlphaTestEffect>();

			// setup our camera bounds with a 1 tile border around the edges (for the outside collision tiles)
			var topLeft = new Vector2(map.TileWidth, map.TileWidth);
			var bottomRight = new Vector2(map.TileWidth * (map.Width - 1),
				map.TileWidth * (map.Height - 1));
			tiledEntity.AddComponent(new CameraBounds(topLeft, bottomRight));


			var playerEntity = CreateEntity("player", new Vector2(256 / 2, 224 / 2));
			_player = playerEntity.AddComponent(new Ninja());
			var collider = playerEntity.AddComponent(new CircleCollider(8));

			collider.CollidesWithLayers = TerrainMask | TargetMask;
			collider.PhysicsLayer = PlayerMask;

			// add a component to have the Camera follow the player
			Camera.Entity.AddComponent(new FollowCamera(playerEntity));

			CreateEntity("blood-monster", new Vector2(216, 112)).AddComponent(new BloodMonster(_player));
			AddPracticeTarget(new Vector2(180, 72));
			AddPracticeTarget(new Vector2(202, 72));
			Gallery = HeroGallery.AddToScene(this, new Vector2(40, 328));

			// stick something to shoot in the level
			var moonTexture = Content.LoadTexture(Nez.Content.Shared.Moon);
			var moonEntity = CreateEntity("moon", new Vector2(580, 460));
			moonEntity.AddComponent(new SpriteRenderer(moonTexture));
			moonEntity.AddComponent(new ProjectileHitDetector());
			moonEntity.AddComponent(new CircleCollider { PhysicsLayer = TargetMask });
		}

		public override void OnStart()
		{
			base.OnStart();
			var hud = Canvas.Stage.AddElement(new Table()).SetFillParent(true).Bottom().Left().Pad(10);
			hud.SetTouchable(Touchable.Disabled);
			var hudStyle = new LabelStyle
			{
				Background = new PrimitiveDrawable(Color.Black, 8, 4)
			};
			var health = new Label($"HP {_player.Health}/{Ninja.MaxHealth}", hudStyle);
			hud.Add(health);
			_player.HealthChanged += value => health.SetText($"HP {value}/{Ninja.MaxHealth}");
			var shot = new Label(_player.WeaponStatus, hudStyle);
			hud.Add(shot).SetPadLeft(6);
			_player.ShotChanged += () => shot.SetText(_player.WeaponStatus);
		}


		protected override void RenderScreenOverlay(Rectangle destination, Point sourceSize)
			=> Gallery?.RenderLabels(Camera, destination, sourceSize);

		void AddPracticeTarget(Vector2 position)
		{
			var target = CreateEntity("practice-target", position);
			target.AddComponent(new NinjaPracticeTarget());
			target.AddComponent(new CircleCollider(8) { PhysicsLayer = TargetMask, IsTrigger = true });
		}

		public Entity CreateProjectiles(Vector2 position, Vector2 velocity)
			=> CreateShot(position, velocity, NinjaShot.Ember, 192f, Color.White);

		internal void FireProjectile(Vector2 nock, Vector2 direction, HeroProjectileRelease release)
		{
			var length = release.Length * release.Scale;
			var texture = Content.LoadTexture(release.Texture ?? Nez.Content.NinjaAdventure.Arrow, premultiplyAlpha: true);
			var entity = CreateEntity(release.Texture == null ? "arrow" : "hero-projectile", nock + direction * length);
			entity.Rotation = System.MathF.Atan2(direction.Y, direction.X);
			entity.Scale = new Vector2(release.Scale);
			entity.AddComponent(new FireballProjectileController(direction * 280f, NinjaShot.Ember, 224f, length));
			// Track the tip of the projectile so its visible impact agrees with the collision sweep.
			entity.AddComponent(new SpriteRenderer(texture) { Origin = new Vector2(release.TipX, release.TipY) });
		}

		internal void FireShot(Vector2 position, Vector2 direction, NinjaShot shot)
		{
			if (shot == NinjaShot.Fan)
			{
				var angle = System.MathF.Atan2(direction.Y, direction.X);
				for (var i = -1; i <= 1; i++)
					CreateShot(position, Mathf.AngleToVector(angle + i * 0.25f, 182f), shot, 124f, Color.Gold);
				return;
			}

			var (speed, range, tint) = shot switch
			{
				NinjaShot.Needle => (245f, 224f, Color.LightSkyBlue),
				NinjaShot.Seeker => (142f, 176f, Color.MediumPurple),
				NinjaShot.Burst => (156f, 144f, Color.OrangeRed),
				_ => (192f, 192f, Color.White)
			};
			CreateShot(position, direction * speed, shot, range, tint);
		}

		Entity CreateShot(Vector2 position, Vector2 velocity, NinjaShot shot, float range, Color tint)
		{
			if (_shotAnimation == null)
			{
				var texture = Content.LoadTexture(Nez.Content.NinjaAdventure.Plume);
				_shotAnimation = new SpriteAnimation(Sprite.SpritesFromAtlas(texture, 16, 16).ToArray(), 10);
			}

			var entity = CreateEntity("projectile", position);
			entity.AddComponent(new FireballProjectileController(velocity, shot, range));
			var animator = entity.AddComponent(new SpriteAnimator { RenderLayer = 1, Color = tint });
			animator.AddAnimation("flight", _shotAnimation).Play("flight");
			return entity;
		}
	}

	sealed class NinjaPracticeTarget : RenderableComponent, IUpdatable, INinjaDamageTarget
	{
		float _hitFlash;
		public override float Width => 18;
		public override float Height => 18;

		void INinjaDamageTarget.TakeHit(int damage) => _hitFlash = 0.18f;
		public void Update() => _hitFlash -= Time.DeltaTime;

		public override void Render(Batcher batcher, Camera camera)
		{
			var position = Entity.Position;
			batcher.DrawCircle(position, 8, Color.DarkSlateGray, 2);
			batcher.DrawCircle(position, 5, _hitFlash > 0 ? Color.White : Color.Teal, 2);
			batcher.DrawPixel(position, Color.DarkSlateGray, 2);
		}
	}
}
