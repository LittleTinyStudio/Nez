using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Nez.Sprites;
using Nez.UI;

namespace Nez.Samples
{
    [SampleScene("Ninja Auto Battle", 11, "All units fight automatically. Space: pause. Tab: speed. R: restart.")]
    public class NinjaAutoBattleScene : SampleScene
    {
        public override void Initialize()
        {
            base.Initialize();
            SetDesignResolution(640, 360, SceneResolutionPolicy.ShowAllPixelPerfect);
            Screen.SetSize(1280, 720);
            ClearColor = new Color(17, 25, 32);
            // Resolve contact after the animators advance, before that frame is drawn.
            CreateEntity("arena").SetUpdateOrder(1).AddComponent(new NinjaBattle());
        }
    }

    // One fixed-step simulation owns every unit, so component update order cannot affect combat.
    sealed class NinjaBattle : RenderableComponent, IUpdatable
    {
        sealed class Fighter
        {
            public int Team, Role, Hp, MaxHp, Mana;
            public Point Home, Cell, Destination;
            public bool Returning;
            public float Cooldown, MoveTime, FeedbackTime;
            public Fighter Target;
            public string Feedback;
            public Color FeedbackColor;
            public Vector2 Position => Sprite.Entity.Position;
            public int Range => Role == 0 ? 1 : Role == 1 ? 5 : 4;
            public SpriteAnimator Sprite;
            public HeroDefinition Hero;
            public HeroAttackDefinition Attack;
        }
        sealed class AttackPresentation
        {
            public Fighter Attacker;
            public AttackTarget[] Targets;
            public bool Empowered;
            public int ReleaseFrame;
            public bool Released;
            public float FlightDistance;

            public bool CanAnimate(Fighter unit) => unit == Attacker
                || Targets.Any(target => target.Fighter == unit && target.Reacting);
        }

        sealed class AttackTarget
        {
            public Fighter Fighter;
            public float TravelDistance;
            public bool Impacted, Reacting;
        }

        static readonly Point[] Directions =
        {
            new Point(1, 0), new Point(-1, 0), new Point(0, -1), new Point(0, 1)
        };
        const int Columns = 6, Rows = 3;
        const float MoveDuration = .32f;
        const float ProjectileSpeed = 540f;
        const float FeedbackDuration = .65f;
        const float FeedbackScale = .85f;
        readonly List<Fighter> units = new List<Fighter>();
        Fighter activeFighter;
        AttackPresentation presentation;
        int nextActor;
        IFont battleFont;
        readonly Dictionary<HeroDefinition, SpriteAtlas> atlases = new Dictionary<HeroDefinition, SpriteAtlas>();
        readonly System.Random random = new System.Random();
        HeroDefinition[][] rosterByRole;
        Material spriteMaterial;
        float accumulator, elapsed;
        bool paused;
        int speed = 1;
        string result;
        Label status;
        const float Step = 1f / 60;
        public override float Width => 640;
        public override float Height => 360;
        public override void OnAddedToEntity()
        {
            var scene = (SampleScene)Entity.Scene;
            battleFont = scene.Content.LoadBitmapFont(Nez.Content.NinjaAdventure.GalleryFont, premultiplyAlpha: true);
            rosterByRole = HeroDefinition.LoadRoster(scene.Content)
                .Select(path => HeroDefinition.Load(scene.Content, path))
                .GroupBy(GetRole).OrderBy(group => group.Key)
                .Select(group => group.ToArray()).ToArray();
            spriteMaterial = new Material(new BlendState
            {
                ColorSourceBlend = Blend.SourceAlpha,
                ColorDestinationBlend = Blend.InverseSourceAlpha,
                AlphaSourceBlend = Blend.One,
                AlphaDestinationBlend = Blend.InverseSourceAlpha
            });
            var table = scene.Canvas.Stage.AddElement(new Table()).SetFillParent(true).Bottom().Left().Pad(12);
            status = new Label("", new LabelStyle { Background = new PrimitiveDrawable(Color.Black, 8, 4) });
            table.Add(status);
            Reset();
        }
        public override void OnRemovedFromEntity()
        {
            foreach (var atlas in atlases.Values)
                ((IDisposable)atlas).Dispose();
            spriteMaterial.Dispose();
        }

        static int GetRole(HeroDefinition hero)
        {
            if (hero.Weapons.Any(weapon => weapon.Name == "Magic"))
                return 2;
            return hero.Weapons.SelectMany(weapon => weapon.Attacks).Any(attack => attack.Release != null) ? 1 : 0;
        }

        void Reset()
        {
            foreach (var u in units) u.Sprite.Entity.Destroy();
            units.Clear();
            activeFighter = null;
            presentation = null;
            nextActor = 0;
            elapsed = accumulator = 0;
            result = null;
            var lineup = rosterByRole.Select(pool =>
            {
                var shuffled = (HeroDefinition[])pool.Clone();
                random.Shuffle(shuffled.AsSpan());
                return shuffled;
            }).ToArray();
            for (int team = 0; team < 2; team++)
                for (int i = 0; i < 6; i++)
                {
                    int role = i / 2;
                    // Fill the outermost column first, with the melee pair in the next column.
                    int slot = (i + 4) % 6;
                    int column = slot / Rows;
                    var cell = new Point(team == 0 ? column : Columns - 1 - column, slot % Rows);
                    var hero = lineup[role][team * 2 + i % 2];
                    if (!atlases.TryGetValue(hero, out var atlas))
                        atlases.Add(hero, atlas = hero.CreateAtlas(keepAttackEffects: true));

                    var actor = Entity.Scene.CreateEntity(hero.Name, CellCenter(cell));
                    actor.Scale = new Vector2(atlas.Sprites[0].SourceRect.Width > 32 ? .65f : 1f);
                    var sprite = actor.AddComponent(new SpriteAnimator { Material = spriteMaterial });
                    sprite.AddAnimationsFromAtlas(atlas).Play(hero.Idle);
                    var attacks = hero.Weapons.SelectMany(weapon => weapon.Attacks);
                    var attack = role == 1 ? attacks.First(item => item.Release != null)
                        : role == 2 ? hero.Weapons.First(weapon => weapon.Name == "Magic").Attacks[0]
                        : attacks.First();
                    var unit = new Fighter
                    {
                        Team = team, Role = role, Home = cell, Cell = cell, Destination = cell,
                        Sprite = sprite, Hero = hero, Attack = attack,
                        Hp = role == 0 ? 240 : 140, MaxHp = role == 0 ? 240 : 140, Cooldown = AttackInterval(role) + i * .04f
                    };
                    Face(unit, team == 1);
                    units.Add(unit);
                }
        }

        static void Face(Fighter unit, bool left)
        {
            unit.Sprite.FlipX = left;
            unit.Sprite.LocalOffset = new Vector2(unit.Hero.SpriteOffsetX * (left ? -1 : 1), 0);
        }
        public void Update()
        {
            if (Input.IsKeyPressed(Keys.R)) Reset();
            if (Input.IsKeyPressed(Keys.Space)) paused = !paused;
            if (Input.IsKeyPressed(Keys.Tab)) speed = speed == 1 ? 2 : speed == 2 ? 4 : 1;

            foreach (var unit in units)
                unit.FeedbackTime = Math.Max(0, unit.FeedbackTime - Time.UnscaledDeltaTime);

            var delta = Math.Min(Time.DeltaTime, .1f) * speed;
            if (!paused)
            {
                if (presentation != null)
                    AdvancePresentation(delta);
                else if (activeFighter != null || result == null)
                {
                    accumulator += delta;
                    while (accumulator >= Step && presentation == null && (activeFighter != null || result == null))
                    {
                        accumulator -= Step;
                        if (activeFighter != null)
                            AdvanceAction(activeFighter);
                        else
                            Tick();
                    }
                }
            }

            foreach (var unit in units)
            {
                if (unit.Hp == 0 && unit.Sprite.AnimationState == SpriteAnimator.State.Completed)
                {
                    unit.Sprite.Enabled = false;
                    continue;
                }

                unit.Sprite.Speed = speed;
                bool frozen = paused || (activeFighter != null && unit != activeFighter
                    && (presentation == null || !presentation.CanAnimate(unit)));
                if (frozen && unit.Sprite.IsRunning)
                    unit.Sprite.Pause();
                else if (!frozen && unit.Sprite.AnimationState == SpriteAnimator.State.Paused)
                    unit.Sprite.UnPause();
            }

            string phase = paused ? "PAUSED"
                : activeFighter == null ? result ?? "FIGHT"
                : activeFighter.Hero.Name + (presentation != null ? " attacks" : activeFighter.Returning ? " returns" : " moves");
            status.SetText($"NINJA AUTO BATTLE | {elapsed:0.0}s | {speed}x | {phase}\n"
                + $"Blue {units.Count(u => u.Team == 0 && u.Hp > 0)} / Red {units.Count(u => u.Team == 1 && u.Hp > 0)}"
                + "   Space: pause   Tab: speed   R: restart");
        }

        void Tick()
        {
            elapsed += Step;
            if (elapsed >= 90)
            {
                result = "TIME LIMIT - DRAW";
                return;
            }

            foreach (var unit in units)
            {
                if (unit.Hp <= 0) continue;
                unit.Cooldown = Math.Max(0, unit.Cooldown - Step);
            }

            // Rotate priority so the same unit doesn't always win ties.
            for (int offset = 0; offset < units.Count; offset++)
            {
                int index = (nextActor + offset) % units.Count;
                var unit = units[index];
                if (unit.Hp <= 0 || unit.Cooldown > 0) continue;
                if (TryAct(unit))
                {
                    activeFighter = unit;
                    nextActor = (index + 1) % units.Count;
                    accumulator = 0;
                    return;
                }
            }
        }

        void AdvanceAction(Fighter unit)
        {
            AdvanceMove(unit);
            if (unit.MoveTime > 0) return;
            if (!unit.Returning && TryAct(unit)) return;

            unit.Returning = true;
            if (unit.Cell == unit.Home)
                EndAction();
            else
                TryStartMove(unit, unit.Home, 0);
        }

        void EndAction()
        {
            activeFighter.Returning = false;
            Face(activeFighter, activeFighter.Team == 1);
            activeFighter = null;
            accumulator = 0;
        }

        bool TryAct(Fighter unit)
        {
            var enemies = units.Where(other => other.Hp > 0 && other.Team != unit.Team)
                .OrderBy(other => Distance(unit.Cell, other.Cell)).ToArray();
            var inRange = enemies.Where(other => other.MoveTime == 0 && Distance(unit.Cell, other.Cell) <= unit.Range).ToArray();
            if (unit.Target?.Hp <= 0) unit.Target = null;
            var target = inRange.Contains(unit.Target) ? unit.Target : inRange.FirstOrDefault();
            if (target != null)
            {
                StartAttack(unit, target, inRange);
                return true;
            }

            // Keep pursuing a reachable target, or try another enemy if the route closes.
            if (unit.Target != null && TryStartMove(unit, unit.Target.Destination, unit.Range))
                return true;

            foreach (var enemy in enemies)
            {
                if (!TryStartMove(unit, enemy.Destination, unit.Range)) continue;
                unit.Target = enemy;
                return true;
            }

            unit.Target = null;
            return false;
        }

        bool TryStartMove(Fighter unit, Point targetCell, int range)
        {
            // A moving unit reserves both its departure cell and its destination until it arrives.
            if (Distance(unit.Cell, targetCell) <= range) return false;
            var blocked = new bool[Columns, Rows];
            foreach (var other in units)
            {
                if (other == unit || other.Hp <= 0) continue;
                blocked[other.Cell.X, other.Cell.Y] = true;
                blocked[other.Destination.X, other.Destination.Y] = true;
            }
            var queue = new Queue<(Point Cell, Point FirstStep)>();
            queue.Enqueue((unit.Cell, unit.Cell));
            blocked[unit.Cell.X, unit.Cell.Y] = true;
            while (queue.Count > 0)
            {
                var (cell, firstStep) = queue.Dequeue();
                if (Distance(cell, targetCell) <= range)
                {
                    unit.Destination = firstStep;
                    unit.MoveTime = MoveDuration;
                    if (firstStep.X != unit.Cell.X) Face(unit, firstStep.X < unit.Cell.X);
                    unit.Sprite.Play(unit.Hero.Walk);
                    return true;
                }

                foreach (var direction in Directions)
                {
                    var neighbor = cell + direction;
                    if (neighbor.X < 0 || neighbor.X >= Columns || neighbor.Y < 0 || neighbor.Y >= Rows
                        || blocked[neighbor.X, neighbor.Y]) continue;
                    blocked[neighbor.X, neighbor.Y] = true;
                    queue.Enqueue((neighbor, cell == unit.Cell ? neighbor : firstStep));
                }
            }
            return false;
        }

        void AdvanceMove(Fighter unit)
        {
            if (unit.MoveTime <= 0) return;
            unit.MoveTime = Math.Max(0, unit.MoveTime - Step);
            unit.Sprite.Entity.Position = Vector2.Lerp(CellCenter(unit.Cell), CellCenter(unit.Destination), 1 - unit.MoveTime / MoveDuration);
            unit.Sprite.RenderLayer = -(int)unit.Position.Y;
            if (unit.MoveTime > 0) return;

            unit.Cell = unit.Destination;
            unit.Sprite.Play(unit.Hero.Idle);
        }

        void StartAttack(Fighter attacker, Fighter target, Fighter[] inRange)
        {
            bool empowered = attacker.Mana >= 100;
            // Mages can hit several targets, and a full mana cast adds one target.
            int targetCount = attacker.Role == 2 ? (empowered ? 3 : 2) : 1;
            if (target.Cell.X != attacker.Cell.X) Face(attacker, target.Cell.X < attacker.Cell.X);
            attacker.Sprite.Play(attacker.Attack.Animation, SpriteAnimator.LoopMode.ClampForever);
            presentation = new AttackPresentation
            {
                Attacker = attacker,
                Empowered = empowered,
                ReleaseFrame = GetReleaseFrame(attacker),
                Targets = new[] { target }.Concat(inRange.Where(other => other != target)).Take(targetCount)
                    .Select(other => new AttackTarget
                    {
                        Fighter = other,
                        TravelDistance = attacker.Role == 0 ? 0 : Vector2.Distance(attacker.Position, other.Position)
                    }).ToArray()
            };
            attacker.Target = null;
            attacker.Cooldown = AttackInterval(attacker.Role);
            accumulator = 0;
        }

        static int GetReleaseFrame(Fighter attacker)
        {
            var attack = attacker.Attack;
            if (attack.Release != null) return attack.Release.Frame;
            if (attacker.Role != 0 && attack.Effect != null) return attack.Effect.FirstFrame;
            if (attack.DamageZones.Length > 0) return attack.DamageZones.Min(zone => zone.FirstFrame);
            return attack.Effect?.FirstFrame ?? attacker.Sprite.FrameCount / 2;
        }

        void AdvancePresentation(float delta)
        {
            var attack = presentation;
            var attacker = attack.Attacker;
            if (!attack.Released)
            {
                if (attacker.Sprite.CurrentFrame < attack.ReleaseFrame
                    && attacker.Sprite.AnimationState != SpriteAnimator.State.Completed) return;
                attack.Released = true;
                attacker.Mana = attack.Empowered ? 0 : Math.Min(100, attacker.Mana + 24);
            }
            else
            {
                attack.FlightDistance += delta * ProjectileSpeed;
            }

            int damage = attack.Empowered ? (attacker.Role == 0 ? 58 : 48) : (attacker.Role == 0 ? 19 : 16);
            foreach (var target in attack.Targets)
            {
                if (target.Impacted || attack.FlightDistance < target.TravelDistance) continue;
                target.Impacted = true;
                target.Reacting = ResolveHit(target.Fighter, damage);
            }

            if (attacker.Sprite.AnimationState != SpriteAnimator.State.Completed
                || attack.Targets.Any(target => !target.Impacted || (target.Reacting
                    && target.Fighter.Sprite.AnimationState != SpriteAnimator.State.Completed))) return;

            foreach (var target in attack.Targets)
                if (target.Reacting && target.Fighter.Hp > 0)
                    target.Fighter.Sprite.Play(target.Fighter.Hero.Idle);
            FinishPresentation(attacker);
        }

        void FinishPresentation(Fighter attacker)
        {
            attacker.Sprite.Play(attacker.Hero.Idle);
            attacker.Returning = attacker.Cell != attacker.Home;
            presentation = null;
            if (!attacker.Returning) EndAction();

            bool blue = units.Any(unit => unit.Hp > 0 && unit.Team == 0);
            bool red = units.Any(unit => unit.Hp > 0 && unit.Team == 1);
            if (!blue || !red) result = blue ? "BLUE WINS" : red ? "RED WINS" : "DRAW";
        }

        bool ResolveHit(Fighter target, int damage)
        {
            double roll = random.NextDouble();
            target.FeedbackTime = FeedbackDuration;
            if (roll < .1)
            {
                target.Feedback = "MISS";
                target.FeedbackColor = Color.LightGray;
                return false;
            }

            bool critical = roll < .3;
            if (critical) damage *= 2;
            target.Feedback = critical ? $"CRIT {damage}" : $"-{damage}";
            target.FeedbackColor = critical ? Color.Gold : Color.White;
            target.Hp = Math.Max(0, target.Hp - damage);
            target.Mana = Math.Min(100, target.Mana + 8);
            var reaction = target.Hp == 0 ? target.Hero.Death : target.Hero.Hurt;
            target.Sprite.Play(reaction, SpriteAnimator.LoopMode.ClampForever);
            return true;
        }

        static float AttackInterval(int role) => role == 1 ? 1.15f : 1.5f;
        static int Distance(Point first, Point second) => Math.Abs(first.X - second.X) + Math.Abs(first.Y - second.Y);
        static Vector2 CellCenter(Point cell) => new Vector2(120 + 80 * cell.X, 100 + 77 * cell.Y);

        public override void Render(Batcher batcher, Camera camera)
        {
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    var center = CellCenter(new Point(x, y));
                    var tile = x < 3 ? new Color(38, 66, 83) : new Color(83, 52, 63);
                    batcher.DrawRect(center.X - 39, center.Y - 37, 78, 74, tile);
                }

            foreach (var unit in units)
            {
                var p = unit.Position;
                if (unit.Sprite.Enabled)
                {
                    var name = unit.Hero.Name;
                    var size = battleFont.MeasureString(name);
                    float scale = Math.Min(.9f, 70f / size.X);
                    var labelSize = size * scale;
                    var labelPosition = new Vector2(MathF.Round(p.X - labelSize.X / 2), MathF.Round(p.Y + 20));
                    batcher.DrawRect(labelPosition.X - 2, labelPosition.Y - 1, labelSize.X + 4, labelSize.Y + 2,
                        new Color(17, 25, 32));
                    batcher.DrawString(battleFont, name, labelPosition, Color.White,
                        0, Vector2.Zero, scale, SpriteEffects.None, 0);
                }
                if (unit.Hp > 0)
                {
                    var color = unit.Team == 0 ? Color.CornflowerBlue : Color.Salmon;
                    batcher.DrawCircle(p + new Vector2(0, 8), 11, color, 1);
                    batcher.DrawRect(p.X - 13, p.Y - 23, 26, 6, Color.Black);
                    batcher.DrawRect(p.X - 13, p.Y - 23, 26f * unit.Hp / unit.MaxHp, 2, color);
                    batcher.DrawRect(p.X - 13, p.Y - 20, 26f * unit.Mana / 100, 1, Color.Gold);
                    float readiness = MathHelper.Clamp(1 - unit.Cooldown / AttackInterval(unit.Role), 0, 1);
                    batcher.DrawRect(p.X - 13, p.Y - 18, 26 * readiness, 1, Color.LightGray);
                }
                if (unit.FeedbackTime > 0)
                {
                    float progress = 1 - unit.FeedbackTime / FeedbackDuration;
                    float rise = 14 * progress * (2 - progress);
                    var position = p - new Vector2(battleFont.MeasureString(unit.Feedback).X * FeedbackScale / 2, 34 + rise);
                    batcher.DrawString(battleFont, unit.Feedback, position, unit.FeedbackColor,
                        0, Vector2.Zero, FeedbackScale, SpriteEffects.None, 0);
                }
            }

            if (presentation == null) return;
            var attacker = presentation.Attacker;
            batcher.DrawCircle(attacker.Position, 16, presentation.Empowered ? Color.Gold : Color.White, 1);
            foreach (var target in presentation.Targets)
            {
                batcher.DrawCircle(target.Fighter.Position, 14, Color.OrangeRed, 1);
                if (presentation.Released && !target.Impacted)
                    batcher.DrawCircle(Vector2.Lerp(attacker.Position, target.Fighter.Position,
                            presentation.FlightDistance / target.TravelDistance),
                        3, attacker.Role == 2 ? Color.Orchid : Color.Gold, 2);
            }
        }

        public NinjaBattle() { RenderLayer = 10; }
    }
}
