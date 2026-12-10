using Nez.Sprites;
using Microsoft.Xna.Framework.Graphics;
using Nez.Textures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;


namespace Nez.Samples
{
	public class Ninja : Component, ITriggerListener, IUpdatable
	{
		internal const int MaxHealth = 3;
		internal int Health { get; private set; } = MaxHealth;
		internal event Action<int> HealthChanged;

		const float BurstChargeTime = 0.6f;
		internal event Action ShotChanged;
		internal string ShotStatus => _shot != NinjaShot.Burst ? _shot.ToString()
			: _charge >= BurstChargeTime ? "Burst ready - release"
			: _charge > 0 ? "Burst charging" : "Burst - hold to charge";
		internal string WeaponStatus => _useHero ? $"{_hero.Name} | {_hero.WeaponName}" : $"Ninja | Shot: {ShotStatus}";

		SpriteAnimator _animator;
		Hero _hero;
		bool _useHero;
		string[] _heroRoster;
		int _heroIndex;

		SubpixelVector2 _subpixelV2 = new SubpixelVector2();
		Mover _mover;
		float _moveSpeed = 100f;
		Vector2 _facing = Vector2.UnitX;
		Vector2 _lastAim;
		NinjaShot _shot;
		float _shotCooldown;
		float _charge;

		VirtualButton _fireInput;
		VirtualIntegerAxis _xAxisInput;
		VirtualIntegerAxis _yAxisInput;
		Vector2 _spawnPosition;
		float _hurtTime;


		public override void OnAddedToEntity()
		{
			_spawnPosition = Entity.Position;
			// load up our character texture atlas. we have different characters in 1 - 6.png for variety
			var characterPng = Random.Range(1, 7);
			var texture = Entity.Scene.Content.LoadTexture("Content/NinjaAdventure/characters/" + characterPng + ".png");
			var sprites = Sprite.SpritesFromAtlas(texture, 16, 16);

			_mover = Entity.AddComponent(new Mover());
			_animator = Entity.AddComponent<SpriteAnimator>();

			// add a shadow that will only be rendered when our player is behind the details layer of the tilemap (RenderLayer -1). The shadow
			// must be in a renderLayer ABOVE the details layer to be visible.
			var shadow = Entity.AddComponent(new SpriteMime(Entity.GetComponent<SpriteRenderer>()));
			shadow.Color = new Color(10, 10, 10, 80);
			shadow.Material = Material.StencilRead();
			shadow.RenderLayer = -2; // ABOVE our tiledmap layer so it is visible

			// extract the animations from the atlas
			_animator.AddAnimation("WalkLeft", new[]
			{
				sprites[2],
				sprites[6],
				sprites[10],
				sprites[14]
			});
			_animator.AddAnimation("WalkRight",new[]
			{
				sprites[3],
				sprites[7],
				sprites[11],
				sprites[15]
			});
			_animator.AddAnimation("WalkDown", new[]
			{
				sprites[0],
				sprites[4],
				sprites[8],
				sprites[12]
			});
			_animator.AddAnimation("WalkUp", new[]
			{
				sprites[1],
				sprites[5],
				sprites[9],
				sprites[13]
			});

			_heroRoster = HeroDefinition.LoadRoster(Entity.Scene.Content);
			_hero = CreateHero(0, shadow);
			SetupInput();
		}

		internal void TakeDamage(int damage)
		{
			if (Health == 0)
				return;

			Health = Math.Max(0, Health - damage);
			_hurtTime = Health == 0 ? 0.75f : 0.2f;
			if (_useHero)
				_hero.PlayDamage(Health == 0);
			else
				_animator.Color = Color.IndianRed;
			if (Health == 0)
			{
				if (!_useHero)
					_animator.Pause();
				_charge = 0;
				ShotChanged?.Invoke();
			}
			HealthChanged?.Invoke(Health);
		}

		internal void RestoreHealth(int amount)
		{
			if (Health == 0 || Health == MaxHealth)
				return;
			Health = Math.Min(MaxHealth, Health + amount);
			HealthChanged?.Invoke(Health);
		}

		public override void OnRemovedFromEntity()
		{
			_hero.Dispose();
			// deregister virtual input
			_fireInput.Deregister();
			_xAxisInput.Deregister();
			_yAxisInput.Deregister();
		}

		public override void DebugRender(Batcher batcher)
		{
			if (_useHero)
				_hero.DebugRender(batcher);
		}

		void SetupInput()
		{
			// setup input for shooting a fireball. we will allow z on the keyboard or a on the gamepad
			_fireInput = new VirtualButton();
			_fireInput.Nodes.Add(new VirtualButton.KeyboardKey(Keys.Z));
			_fireInput.Nodes.Add(new VirtualButton.GamePadButton(0, Buttons.A));

			// horizontal input from dpad, left stick or keyboard left/right
			_xAxisInput = new VirtualIntegerAxis();
			_xAxisInput.Nodes.Add(new VirtualAxis.GamePadDpadLeftRight());
			_xAxisInput.Nodes.Add(new VirtualAxis.GamePadLeftStickX());
			_xAxisInput.Nodes.Add(new VirtualAxis.KeyboardKeys(VirtualInput.OverlapBehavior.TakeNewer, Keys.Left,Keys.Right));
			_xAxisInput.Nodes.Add(new VirtualAxis.KeyboardKeys(VirtualInput.OverlapBehavior.TakeNewer, Keys.A, Keys.D));

			// vertical input from dpad, left stick or keyboard up/down
			_yAxisInput = new VirtualIntegerAxis();
			_yAxisInput.Nodes.Add(new VirtualAxis.GamePadDpadUpDown());
			_yAxisInput.Nodes.Add(new VirtualAxis.GamePadLeftStickY());
			_yAxisInput.Nodes.Add(new VirtualAxis.KeyboardKeys(VirtualInput.OverlapBehavior.TakeNewer, Keys.Up,Keys.Down));
			_yAxisInput.Nodes.Add(new VirtualAxis.KeyboardKeys(VirtualInput.OverlapBehavior.TakeNewer, Keys.W, Keys.S));
		}

		void IUpdatable.Update()
		{
			var gallery = ((NinjaAdventureScene)Entity.Scene).Gallery;
			if (_hurtTime > 0)
			{
				_hurtTime -= Time.DeltaTime;
				if (_hurtTime <= 0)
					_animator.Color = Color.White;
			}

			if (Health == 0)
			{
				if (_hurtTime > 0 || (_useHero && _hero.IsPlayingAction))
				{
					gallery?.ApplyInput(Vector2.Zero, Vector2.Zero, false, _moveSpeed);
					return;
				}
				_subpixelV2.Reset();
				Entity.Position = _spawnPosition;
				Health = MaxHealth;
				HealthChanged?.Invoke(Health);
			}

			var gamepad = Input.GamePads[0];
			if (Input.IsKeyPressed(Keys.Tab) || gamepad.IsButtonPressed(Buttons.Y))
				SetHeroMode(!_useHero);

			var moveDir = new Vector2(_xAxisInput.Value, _yAxisInput.Value);
			var facing = _facing;
			if (moveDir.Y != 0)
				facing = new Vector2(0, moveDir.Y);
			else if (moveDir.X != 0)
				facing = new Vector2(moveDir.X, 0);

			var aim = new Vector2(
				(Input.IsKeyDown(Keys.L) ? 1 : 0) - (Input.IsKeyDown(Keys.J) ? 1 : 0),
				(Input.IsKeyDown(Keys.K) ? 1 : 0) - (Input.IsKeyDown(Keys.I) ? 1 : 0));
			if (aim == Vector2.Zero)
			{
				var stick = gamepad.GetRightStick(0.3f);
				aim = new Vector2(stick.X, -stick.Y);
			}
			if (aim == Vector2.Zero && _fireInput.IsDown)
				aim = facing;

			var switchWeapon = Input.IsKeyPressed(Keys.Q) || gamepad.IsButtonPressed(Buttons.RightShoulder);
			gallery?.ApplyInput(moveDir, aim, switchWeapon, _moveSpeed);

			if (_useHero)
			{
				if (Input.IsKeyPressed(Keys.E) || gamepad.IsButtonPressed(Buttons.LeftShoulder))
					SelectNextHero();
				if (switchWeapon)
					_hero.ToggleWeapon();
				_hero.Update(moveDir, aim);
				if (_hero.LocksMovement)
					return;
			}

			if (moveDir != Vector2.Zero)
			{
				_facing = facing;
				var movement = moveDir * _moveSpeed * Time.DeltaTime;
				_mover.CalculateMovement(ref movement, out _);
				_subpixelV2.Update(ref movement);
				_mover.ApplyMovement(movement);
			}

			if (_useHero)
				return;

			PlayNinjaMovement(moveDir);
			if (gamepad.IsButtonPressed(Buttons.RightShoulder))
				SelectShot((NinjaShot)(((int)_shot + 1) % 5));
			for (var i = 0; i < 5; i++)
			{
				if (Input.IsKeyPressed(Keys.D1 + i))
					SelectShot((NinjaShot)i);
			}
			UpdateShooting(aim, Time.DeltaTime);
		}

		internal void SetHeroMode(bool enabled)
		{
			if (_useHero == enabled)
				return;
			_useHero = enabled;
			_charge = 0;
			_shotCooldown = 0;
			_animator.Color = Color.White;
			if (enabled)
				_hero.Activate(_facing.X);
			else
			{
				_hero.Deactivate();
				_animator.Play(NinjaWalkAnimation(_facing));
				_animator.Pause();
			}
			ShotChanged?.Invoke();
		}

		internal void SelectNextHero()
		{
			if (!_useHero || _hero.IsPlayingAction || _heroRoster.Length < 2)
				return;

			var index = (_heroIndex + 1) % _heroRoster.Length;
			var next = CreateHero(index, Entity.GetComponent<SpriteMime>());
			_hero.Deactivate();
			_hero.Dispose();
			_hero = next;
			_heroIndex = index;
			_hero.Activate(_facing.X);
			ShotChanged?.Invoke();
		}

		Hero CreateHero(int index, SpriteMime shadow)
		{
			var hero = new Hero((NinjaAdventureScene)Entity.Scene, _animator, shadow, _heroRoster[index]);
			hero.WeaponChanged += () => ShotChanged?.Invoke();
			return hero;
		}

		void PlayNinjaMovement(Vector2 movement)
		{
			if (movement == Vector2.Zero)
			{
				_animator.Pause();
				return;
			}
			var animation = NinjaWalkAnimation(movement);
			if (!_animator.IsAnimationActive(animation))
				_animator.Play(animation);
			else
				_animator.UnPause();
		}

		static string NinjaWalkAnimation(Vector2 direction)
		{
			if (direction.Y < 0)
				return "WalkUp";
			if (direction.Y > 0)
				return "WalkDown";
			return direction.X < 0 ? "WalkLeft" : "WalkRight";
		}

		internal void SelectShot(NinjaShot shot)
		{
			if (_shot == shot)
				return;
			_shot = shot;
			_charge = 0;
			ShotChanged?.Invoke();
		}

		internal void UpdateShooting(Vector2 aim, float deltaTime)
		{
			_shotCooldown -= deltaTime;
			var scene = (NinjaAdventureScene)Entity.Scene;
			if (aim != Vector2.Zero)
			{
				_lastAim = Math.Abs(aim.X) >= Math.Abs(aim.Y)
					? new Vector2(Math.Sign(aim.X), 0) : new Vector2(0, Math.Sign(aim.Y));
				if (_shot == NinjaShot.Burst)
				{
					var wasCharging = _charge > 0;
					var wasReady = _charge >= BurstChargeTime;
					_charge = Math.Min(_charge + deltaTime, BurstChargeTime);
					if (!wasCharging || (!wasReady && _charge >= BurstChargeTime))
						ShotChanged?.Invoke();
				}
				else if (_shotCooldown <= 0)
				{
					scene.FireShot(Entity.Position, _lastAim, _shot);
					_shotCooldown = _shot switch { NinjaShot.Fan => 0.34f, NinjaShot.Needle => 0.27f, _ => 0.2f };
				}
			}
			else if (_charge > 0)
			{
				if (_charge >= BurstChargeTime)
					scene.FireShot(Entity.Position, _lastAim, NinjaShot.Burst);
				_charge = 0;
				ShotChanged?.Invoke();
			}
		}

		#region ITriggerListener implementation

		void ITriggerListener.OnTriggerEnter(Collider other, Collider self)
		{
			Debug.Log("triggerEnter: {0}", other.Entity.Name);
		}


		void ITriggerListener.OnTriggerExit(Collider other, Collider self)
		{
			Debug.Log("triggerExit: {0}", other.Entity.Name);
		}

		#endregion
	}
}
