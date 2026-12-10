using System;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Nez.Aseprite;
using Nez.Sprites;
using Nez.Systems;

namespace Nez.Samples
{
	sealed class HeroDefinition
	{
		public string Name { get; set; }
		public string Sprite { get; set; }
		public float SpriteOffsetX { get; set; }
		public string Idle { get; set; }
		public string Walk { get; set; }
		public string Hurt { get; set; }
		public string Death { get; set; }
		public HeroEnemyDefinition Enemy { get; set; }
		public HeroWeaponDefinition[] Weapons { get; set; }

		public static HeroDefinition Load(NezContentManager content, string path)
		{
			var hero = JsonSerializer.Deserialize<HeroDefinition>(content.LoadJson(path), new JsonSerializerOptions(JsonSerializerDefaults.Web));
			if (hero == null || string.IsNullOrWhiteSpace(hero.Name) || string.IsNullOrWhiteSpace(hero.Sprite)
				|| hero.Weapons == null || hero.Weapons.Length == 0)
				throw new InvalidDataException($"Hero configuration '{path}' requires a name, sprite and at least one weapon.");
			return hero;
		}

		public SpriteAtlas CreateAtlas()
		{
			var sprite = AsepriteFileLoader.Load(Sprite);
			PrepareAnimations(sprite);
			return sprite.ToSpriteAtlas();
		}

		void PrepareAnimations(AsepriteFile sprite)
		{
			FindTag(sprite, Idle);
			FindTag(sprite, Walk);
			FindTag(sprite, Hurt);
			FindTag(sprite, Death);
			foreach (var weapon in Weapons)
			{
				if (weapon == null || string.IsNullOrWhiteSpace(weapon.Name) || weapon.Attacks == null || weapon.Attacks.Length == 0)
					throw new InvalidDataException($"Hero '{Name}' has a weapon without a name or attacks.");

				foreach (var attack in weapon.Attacks)
				{
					var tag = FindTag(sprite, attack?.Animation);
					var lastFrame = tag.To - tag.From;
					if (attack.DamageZones == null || (attack.DamageZones.Length == 0 && attack.Arrow == null))
						throw new InvalidDataException($"Hero '{Name}' attack '{tag.Name}' requires a damage zone or arrow.");
					if (attack.Arrow != null && (attack.Arrow.Frame < 0 || attack.Arrow.Frame > lastFrame))
						throw new InvalidDataException($"Hero '{Name}' attack '{tag.Name}' has an invalid arrow release frame.");
					foreach (var zone in attack.DamageZones)
					{
						if (zone == null || zone.FirstFrame < 0 || zone.LastFrame < zone.FirstFrame || zone.LastFrame > lastFrame
							|| zone.Width <= 0 || zone.Height <= 0 || attack.Damage <= 0)
							throw new InvalidDataException($"Hero '{Name}' attack '{tag.Name}' has an invalid damage zone.");
					}
					if (!string.IsNullOrEmpty(attack.HiddenLayer))
						for (var frame = tag.From; frame <= tag.To; frame++)
							sprite.Frames[frame].Cels.RemoveAll(cel => cel.Layer.Name == attack.HiddenLayer);
				}
			}
		}

		AsepriteTag FindTag(AsepriteFile sprite, string animation)
			=> sprite.Tags.Find(tag => tag.Name == animation)
				?? throw new InvalidDataException($"Hero '{Name}' is missing animation '{animation}' in '{Sprite}'.");
	}

	sealed class HeroEnemyDefinition
	{
		public int Health { get; set; }
		public float ColliderRadius { get; set; }
		public float AggroDistance { get; set; }
		public float MoveSpeed { get; set; }
		public float AttackRecovery { get; set; }
	}

	sealed class HeroWeaponDefinition
	{
		public string Name { get; set; }
		public HeroAttackDefinition[] Attacks { get; set; }
	}

	sealed class HeroAttackDefinition
	{
		public string Animation { get; set; }
		public bool LocksMovement { get; set; }
		public string HiddenLayer { get; set; }
		public int Damage { get; set; } = 1;
		public HeroDamageZone[] DamageZones { get; set; } = Array.Empty<HeroDamageZone>();
		public HeroArrowRelease Arrow { get; set; }
	}

	sealed class HeroDamageZone
	{
		// Frames are zero-based within the attack tag. Coordinates are relative to the right-facing hero.
		public int FirstFrame { get; set; }
		public int LastFrame { get; set; }
		public float X { get; set; }
		public float Y { get; set; }
		public float Width { get; set; }
		public float Height { get; set; }

		public bool IsActive(int frame) => frame >= FirstFrame && frame <= LastFrame;

		public RectangleF ToWorld(Vector2 position, bool flipX)
		{
			var x = flipX ? -X - Width : X;
			return new RectangleF(position.X + x, position.Y + Y, Width, Height);
		}
	}

	sealed class HeroArrowRelease
	{
		public int Frame { get; set; }
		public float NockX { get; set; }
		public float NockY { get; set; }
	}
}
