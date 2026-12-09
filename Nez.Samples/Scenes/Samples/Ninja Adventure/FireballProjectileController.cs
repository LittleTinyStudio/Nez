using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Nez.Samples
{
	internal enum NinjaShot { Ember, Fan, Needle, Seeker, Burst }

	internal interface INinjaShotTarget
	{
		void TakeProjectileHit(int damage);
	}

	public class FireballProjectileController : Component, IUpdatable
	{
		public Vector2 Velocity;
		readonly NinjaShot _shot;
		readonly HashSet<Collider> _pierced;
		float _remainingRange;
		float _launchAdvance;

		public FireballProjectileController(Vector2 velocity) : this(velocity, NinjaShot.Ember, 192f) { }

		internal FireballProjectileController(Vector2 velocity, NinjaShot shot, float range, float launchAdvance = 0)
		{
			Velocity = velocity;
			_shot = shot;
			_remainingRange = range;
			_launchAdvance = launchAdvance;
			if (shot == NinjaShot.Needle)
				_pierced = new HashSet<Collider>();
		}

		void IUpdatable.Update()
		{
			var speed = Velocity.Length();
			if (speed == 0)
			{
				Entity.Destroy();
				return;
			}

			var distance = Math.Min(speed * Time.DeltaTime + _launchAdvance, _remainingRange);
			if (distance <= 0)
				return;

			var direction = Velocity / speed;
			// Include the distance between the bow and the tip in the first collision sweep.
			var start = Entity.Position - direction * _launchAdvance;
			_launchAdvance = 0;
			if (_shot == NinjaShot.Seeker)
			{
				direction = Steer(start, direction);
				Velocity = direction * speed;
			}

			var wall = Physics.Linecast(start, start + direction * distance, NinjaAdventureScene.TerrainMask);
			// Keep the impact on the approach side of a wall, even for very short steps.
			var end = wall.Collider == null ? start + direction * distance
				: start + direction * Math.Clamp(Vector2.Distance(start, wall.Point) - 0.05f, 0, distance);
			var closest = SweepTargets(start, end, out var fraction);
			Entity.Position = Vector2.Lerp(start, end, fraction);
			_remainingRange -= distance;
			if (closest == null && wall.Collider == null && _remainingRange > 0)
				return;

			if (_shot == NinjaShot.Burst)
				Detonate(Entity.Position);
			else
				closest?.TakeProjectileHit(1);

			Entity.Destroy();
		}

		INinjaShotTarget SweepTargets(Vector2 start, Vector2 end, out float fraction)
		{
			fraction = 1f;
			INinjaShotTarget closest = null;
			var min = Vector2.Min(start, end) - Vector2.One;
			var size = Vector2.Max(start, end) - min + Vector2.One;
			var bounds = new RectangleF(min.X, min.Y, size.X, size.Y);
			foreach (var collider in Physics.BoxcastBroadphase(bounds, NinjaAdventureScene.TargetMask))
			{
				if (!collider.Enabled || !collider.Entity.TryGetComponent<INinjaShotTarget>(out var target))
					continue;

				var hitFraction = 0f;
				if (!collider.Shape.ContainsPoint(start))
				{
					if (start == end || !collider.Shape.CollidesWithLine(start, end, out var hit) || hit.Fraction > 1f)
						continue;
					hitFraction = hit.Fraction;
				}

				if (_pierced != null)
				{
					if (_pierced.Add(collider))
						target.TakeProjectileHit(1);
				}
				else if (hitFraction <= fraction)
				{
					closest = target;
					fraction = hitFraction;
				}
			}

			return closest;
		}

		static Vector2 Steer(Vector2 position, Vector2 direction)
		{
			const float radius = 100f;
			var bounds = new RectangleF(position.X - radius, position.Y - radius, radius * 2, radius * 2);
			var nearest = radius * radius;
			var aim = direction;
			foreach (var collider in Physics.BoxcastBroadphase(bounds, NinjaAdventureScene.TargetMask))
			{
				var center = collider.Bounds.Center;
				var offset = center - position;
				var distanceSquared = offset.LengthSquared();
				if (!collider.Enabled || distanceSquared <= 0 || distanceSquared >= nearest)
					continue;

				var towards = offset / MathF.Sqrt(distanceSquared);
				if (Vector2.Dot(direction, towards) < 0.5f ||
				    Physics.Linecast(position, center, NinjaAdventureScene.TerrainMask).Collider != null)
					continue;

				nearest = distanceSquared;
				aim = towards;
			}

			var angle = Mathf.ApproachAngleRadians(MathF.Atan2(direction.Y, direction.X),
				MathF.Atan2(aim.Y, aim.X), 7f * Time.DeltaTime);
			return Mathf.AngleToVector(angle, 1);
		}

		void Detonate(Vector2 position)
		{
			const float radius = 34f;
			var bounds = new RectangleF(position.X - radius, position.Y - radius, radius * 2, radius * 2);
			foreach (var collider in Physics.BoxcastBroadphase(bounds, NinjaAdventureScene.TargetMask))
			{
				var targetBounds = collider.Bounds;
				var center = targetBounds.Center;
				var reach = radius + targetBounds.Width * 0.5f;
				if (collider.Enabled && Vector2.DistanceSquared(position, center) <= reach * reach &&
				    (center == position || Physics.Linecast(position, center, NinjaAdventureScene.TerrainMask).Collider == null) &&
				    collider.Entity.TryGetComponent<INinjaShotTarget>(out var target))
					target.TakeProjectileHit(2);
			}

			Entity.Scene.CreateEntity("ember-burst", position).AddComponent(new BurstFlash(radius));
		}

		sealed class BurstFlash : RenderableComponent, IUpdatable
		{
			const float Lifetime = 0.22f;
			readonly float _radius;
			float _elapsed;

			public BurstFlash(float radius) => _radius = radius;
			public override float Width => _radius * 2;
			public override float Height => _radius * 2;

			public void Update()
			{
				_elapsed += Time.DeltaTime;
				if (_elapsed >= Lifetime)
					Entity.Destroy();
			}

			public override void Render(Batcher batcher, Camera camera)
			{
				var progress = _elapsed / Lifetime;
				batcher.DrawCircle(Entity.Position, MathHelper.Lerp(5, _radius, progress),
					Color.OrangeRed * (1 - progress), 2);
			}
		}
	}
}
