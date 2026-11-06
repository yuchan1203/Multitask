using System.Collections.Generic;
using System.Reflection;
using Multitask.Gameplay;
using Multitask.Minigames;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Automatic players for the catalog loop videos (see <see cref="CatalogVideoRecorder"/>). Each bot only looks at
    /// what is on screen (the player, pooled hazards "&lt;template&gt; (Pooled)", targets) and calls the module's
    /// TickGame once per frame, so a recording is the real game at a fixed 30fps. A bot can expose several
    /// <see cref="Variants"/> (e.g. how early to jump); the recorder keeps the one that takes the least damage.
    /// </summary>
    internal abstract class CatalogBot
    {
        protected IMinigameModule Module;
        protected RectTransform Area;
        protected int Variant;

        public abstract string FamilyId { get; }
        public abstract string VariantPath { get; }
        public virtual int Variants => 1;

        public void Begin(IMinigameModule module, RectTransform area, int variant)
        {
            Module = module;
            Area = area;
            Variant = variant;
            OnBegin();
        }

        protected virtual void OnBegin() { }

        public abstract void Step(float deltaTime);

        protected T Field<T>(string name) where T : class
        {
            FieldInfo field = Module.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(Module) as T;
        }

        protected RectTransform Player => Field<RectTransform>("player");

        /// <summary>Active pooled instances of the module's template field (hazards, meteors, obstacles).</summary>
        protected List<RectTransform> Pooled(string templateField)
        {
            var result = new List<RectTransform>();
            GameObject template = Field<GameObject>(templateField);
            if (template == null) return result;
            string name = template.name + " (Pooled)";
            foreach (RectTransform child in Area.GetComponentsInChildren<RectTransform>(false))
            {
                if (child.name == name) result.Add(child);
            }

            return result;
        }

        protected static float Steer(float position, float target, float velocity, float gain = 30f)
        {
            return Mathf.Clamp((target - position - 4f * velocity) / gain, -1f, 1f);
        }
    }

    /// <summary>Dodge (arrows, falling shots): stand where the nearest shots are farthest away.</summary>
    internal sealed class DodgeBot : CatalogBot
    {
        private float previousX;

        public override string FamilyId => "dodge";
        public override string VariantPath => "Assets/07.Datas/Variants/dodge-arrow.asset";
        public override int Variants => 3;

        protected override void OnBegin() => previousX = Player.anchoredPosition.x;

        public override void Step(float deltaTime)
        {
            var module = (DodgeMinigameModule)Module;
            Rect bounds = Area.rect;
            float x = Player.anchoredPosition.x;
            float y = Player.anchoredPosition.y;
            float lookAhead = 140f + Variant * 70f;
            float best = x;
            float bestScore = float.MinValue;
            for (float candidate = bounds.xMin + 40f; candidate <= bounds.xMax - 40f; candidate += 12f)
            {
                float clearance = 220f;
                foreach (RectTransform hazard in Pooled("hazardTemplate"))
                {
                    float above = hazard.anchoredPosition.y - y;
                    if (above < -20f || above > lookAhead + 200f) continue;
                    clearance = Mathf.Min(clearance, Mathf.Abs(candidate - hazard.anchoredPosition.x));
                }

                float score = clearance - 0.06f * Mathf.Abs(candidate - x) - 0.03f * Mathf.Abs(candidate);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            float velocity = x - previousX;
            previousX = x;
            module.TickGame(deltaTime, new Vector2(Steer(x, best, velocity), 0f));
        }
    }

    /// <summary>Shoot (arrows, falling meteors): slide under the lowest meteor; the gun fires by itself.</summary>
    internal sealed class ShootBot : CatalogBot
    {
        private float previousX;

        public override string FamilyId => "shoot";
        public override string VariantPath => "Assets/07.Datas/Variants/shoot-arrow.asset";

        protected override void OnBegin() => previousX = Player.anchoredPosition.x;

        public override void Step(float deltaTime)
        {
            var module = (ShootMinigameModule)Module;
            float x = Player.anchoredPosition.x;
            float target = x;
            float lowest = float.MaxValue;
            foreach (RectTransform meteor in Pooled("targetTemplate"))
            {
                if (meteor.anchoredPosition.y < lowest)
                {
                    lowest = meteor.anchoredPosition.y;
                    target = meteor.anchoredPosition.x;
                }
            }

            float velocity = x - previousX;
            previousX = x;
            module.TickGame(deltaTime, Steer(x, target, velocity));
        }
    }

    /// <summary>Lane dodge (arrows): step to the nearest lane no arrow is about to cross.</summary>
    internal sealed class LaneBot : CatalogBot
    {
        private static readonly float[] LaneFractions = { 54.3f / 479f, 146.9f / 479f, 239.5f / 479f, 332.1f / 479f, 420.7f / 479f };
        private const float LaneSpan = 500f;
        private int cooldownFrames;

        public override string FamilyId => "lane-dodge";
        public override string VariantPath => "Assets/07.Datas/Variants/lane-arrow.asset";
        public override int Variants => 3;

        private static float LaneX(int lane) => LaneFractions[lane] * LaneSpan - LaneSpan * 0.5f;

        public override void Step(float deltaTime)
        {
            var module = (LaneDodgeMinigameModule)Module;
            int current = module.CurrentLane;
            float playerY = Player.anchoredPosition.y;
            float reach = 150f + Variant * 60f;
            bool Danger(int lane)
            {
                foreach (RectTransform hazard in Pooled("hazardTemplate"))
                {
                    if (Mathf.Abs(hazard.anchoredPosition.x - LaneX(lane)) < 40f &&
                        Mathf.Abs(hazard.anchoredPosition.y - playerY) < reach) return true;
                }

                return false;
            }

            int direction = 0;
            if (cooldownFrames > 0)
            {
                cooldownFrames--;
            }
            else if (Danger(current))
            {
                int bestLane = current;
                for (int offset = 1; offset < LaneFractions.Length && bestLane == current; offset++)
                {
                    foreach (int lane in new[] { current - offset, current + offset })
                    {
                        if (lane < 0 || lane >= LaneFractions.Length || Danger(lane)) continue;
                        bestLane = lane;
                        break;
                    }
                }

                direction = bestLane == current ? 0 : (int)Mathf.Sign(bestLane - current);
                if (direction != 0) cooldownFrames = 6;
            }

            module.TickGame(deltaTime, direction);
        }
    }

    /// <summary>XY dodge (arrows, 5x5 grid): keep out of every row and column an arrow is sliding along.</summary>
    internal sealed class GridBot : CatalogBot
    {
        private static readonly float[] CellFractions = { 28f / 280f, 84f / 280f, 140f / 280f, 196f / 280f, 252f / 280f };
        private const float GridSpan = 224f;
        private readonly Dictionary<RectTransform, Vector2> lastSeen = new();
        private int cooldownFrames;

        public override string FamilyId => "xy-dodge";
        public override string VariantPath => "Assets/07.Datas/Variants/grid-arrow.asset";
        public override int Variants => 3;

        private static float CellCoordinate(int cell) => CellFractions[cell] * GridSpan - GridSpan * 0.5f;

        public override void Step(float deltaTime)
        {
            var module = (GridDodgeMinigameModule)Module;
            var threats = new List<(Vector2 position, Vector2 velocity)>();
            var seen = new Dictionary<RectTransform, Vector2>();
            foreach (RectTransform hazard in Pooled("hazardTemplate"))
            {
                Vector2 position = hazard.anchoredPosition;
                Vector2 velocity = lastSeen.TryGetValue(hazard, out Vector2 before) ? position - before : Vector2.zero;
                seen[hazard] = position;
                threats.Add((position, velocity));
            }

            lastSeen.Clear();
            foreach (KeyValuePair<RectTransform, Vector2> pair in seen) lastSeen[pair.Key] = pair.Value;

            float reach = 90f + Variant * 50f;
            bool Danger(Vector2Int cell)
            {
                Vector2 center = new(CellCoordinate(cell.x), CellCoordinate(cell.y));
                foreach ((Vector2 position, Vector2 velocity) in threats)
                {
                    bool horizontal = Mathf.Abs(velocity.x) >= Mathf.Abs(velocity.y);
                    float across = horizontal ? Mathf.Abs(position.y - center.y) : Mathf.Abs(position.x - center.x);
                    if (across > 26f) continue;
                    float along = horizontal ? center.x - position.x : center.y - position.y;
                    float speed = horizontal ? velocity.x : velocity.y;
                    bool approaching = Mathf.Abs(speed) < 0.01f || Mathf.Sign(along) == Mathf.Sign(speed);
                    if (approaching && Mathf.Abs(along) < reach + 40f) return true;
                    if (Mathf.Abs(along) < 30f) return true;
                }

                return false;
            }

            Vector2Int current = module.CurrentCell;
            Vector2Int direction = Vector2Int.zero;
            if (cooldownFrames > 0)
            {
                cooldownFrames--;
            }
            else if (Danger(current))
            {
                Vector2Int best = current;
                float bestDistance = float.MaxValue;
                for (int x = 0; x < 5; x++)
                for (int y = 0; y < 5; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = Mathf.Abs(x - current.x) + Mathf.Abs(y - current.y) + 0.1f * (Mathf.Abs(x - 2) + Mathf.Abs(y - 2));
                    if (!Danger(cell) && distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }

                if (best.x != current.x) direction.x = (int)Mathf.Sign(best.x - current.x);
                else if (best.y != current.y) direction.y = (int)Mathf.Sign(best.y - current.y);
                if (direction != Vector2Int.zero) cooldownFrames = 5;
            }

            module.TickGame(deltaTime, direction);
        }
    }

    /// <summary>Balance (arrows): tilt the bar so the ball rolls back to the middle.</summary>
    internal sealed class BalanceBot : CatalogBot
    {
        private const float WobbleSeconds = 4f;
        private float previousAlong;
        private float elapsed;

        public override string FamilyId => "balance";
        public override string VariantPath => "Assets/07.Datas/Variants/balance-arrow.asset";
        public override int Variants => 3;

        private BalanceMotionModel Motion => Field<BalanceMotionModel>("motion");

        public override void Step(float deltaTime)
        {
            var module = (BalanceMinigameModule)Module;
            BalanceMotionModel motion = Motion;
            float along = motion.AlongBar;
            float velocity = along - previousAlong;
            previousAlong = along;
            // Steer the ball back and forth (a player keeping it alive, not a still picture), every WobbleSeconds.
            elapsed += deltaTime;
            float goal = 75f * Mathf.Sin(elapsed * 2f * Mathf.PI / WobbleSeconds);
            // A positive angle (left side down) rolls the ball left, so lean toward the side the ball is on.
            float gain = 0.12f + Variant * 0.04f;
            float desired = Mathf.Clamp(gain * (along - goal) + 6f * velocity, -18f, 18f);
            float input = Mathf.Clamp((desired - motion.Angle) / 6f, -1f, 1f);
            if (Mathf.Abs(input) < 0.02f) input = 0.02f * Mathf.Sign(desired - motion.Angle + 0.0001f);
            module.TickGame(deltaTime, input);
        }
    }

    /// <summary>Jump (action key): jump when a rolling obstacle gets close enough.</summary>
    internal sealed class JumpBot : CatalogBot
    {
        public override string FamilyId => "jump";
        public override string VariantPath => "Assets/07.Datas/Variants/jump-right-shift.asset";
        public override int Variants => 8;

        public override void Step(float deltaTime)
        {
            var module = (JumpMinigameModule)Module;
            float trigger = 50f + Variant * 18f;
            float playerX = Player.anchoredPosition.x;
            bool jump = false;
            if (module.IsGrounded)
            {
                foreach (RectTransform obstacle in Pooled("obstacleTemplate"))
                {
                    float gap = playerX - obstacle.anchoredPosition.x;
                    if (gap > 0f && gap < trigger) jump = true;
                }
            }

            module.TickGame(deltaTime, jump);
        }
    }

    /// <summary>Fly (action key): flap to stay above or below the next obstacle bar.</summary>
    internal sealed class FlightBot : CatalogBot
    {
        private readonly List<FlightMinigameModule.ObstacleSnapshot> obstacles = new();
        private float previousY;
        private int flapCooldown;

        public override string FamilyId => "fly";
        public override string VariantPath => "Assets/07.Datas/Variants/fly-right-shift.asset";
        public override int Variants => 4;

        protected override void OnBegin() => previousY = ((FlightMinigameModule)Module).PlayerPositionPx.y;

        public override void Step(float deltaTime)
        {
            var module = (FlightMinigameModule)Module;
            Rect bounds = module.BoundsPx;
            float x = module.PlayerPositionPx.x;
            float y = module.PlayerPositionPx.y;
            float margin = 40f + Variant * 15f;
            // Cruise in the middle; for the next plane, pass on whichever side is reachable and closer.
            float target = 0f;
            float nearest = 320f;
            float clearance = module.PlayerSizePx.y * 0.5f + 8f;
            module.CopyObstacles(obstacles);
            foreach (FlightMinigameModule.ObstacleSnapshot obstacle in obstacles)
            {
                float ahead = obstacle.Position.x - x;
                if (ahead < -60f || ahead > nearest) continue;
                nearest = ahead;
                float half = obstacle.Height * 0.5f;
                float above = obstacle.Position.y + half + margin;
                float below = obstacle.Position.y - half - margin;
                bool canAbove = above <= bounds.yMax - clearance;
                bool canBelow = below >= bounds.yMin + clearance;
                if (canAbove && canBelow) target = Mathf.Abs(above - y) <= Mathf.Abs(below - y) ? above : below;
                else if (canAbove) target = above;
                else if (canBelow) target = below;
                else target = bounds.yMax - (obstacle.Position.y + half) > (obstacle.Position.y - half) - bounds.yMin
                    ? bounds.yMax - clearance : bounds.yMin + clearance;
            }

            float velocity = y - previousY;
            previousY = y;
            bool flap = false;
            if (flapCooldown > 0) flapCooldown--;
            else if (y + 6f * velocity < target)
            {
                flap = true;
                flapCooldown = 4;
            }

            module.TickGame(deltaTime, flap);
        }
    }

    /// <summary>Click (action key): tap steadily to keep the gauge high.</summary>
    internal sealed class ClickBot : CatalogBot
    {
        private int sinceTap;

        public override string FamilyId => "click";
        public override string VariantPath => "Assets/07.Datas/Variants/click-right-shift.asset";
        public override int Variants => 3;

        public override void Step(float deltaTime)
        {
            var module = (ClickGaugeMinigameModule)Module;
            sinceTap++;
            float threshold = 0.7f + Variant * 0.1f;
            // The gauge runs 0..100, drains 24 per second and gains 10 per tap.
            bool tap = sinceTap >= 4 && module.Gauge < threshold * 100f;
            if (tap) sinceTap = 0;
            module.TickGame(deltaTime, tap);
        }
    }

    /// <summary>Enter (arrows, two axes): walk into the glowing target, then back to the middle.</summary>
    internal sealed class EnterBot : CatalogBot
    {
        private const int ReactionFrames = 18;
        private const float WalkingPace = 0.55f;
        private int activeFrames;

        public override string FamilyId => "enter";
        public override string VariantPath => "Assets/07.Datas/Variants/enter-arrow.asset";

        public override void Step(float deltaTime)
        {
            var module = (EnterTargetMinigameModule)Module;
            Vector2 position = Player.anchoredPosition;
            RectTransform target = Field<RectTransform>("target");
            bool active = module.IsTargetActive && target != null;
            // React like a person (the target stays on screen long enough to be seen) and move at a walking pace;
            // between targets walk back to the middle, so every cycle starts from the same picture.
            activeFrames = active ? activeFrames + 1 : 0;
            Vector2 goal = active ? (activeFrames > ReactionFrames ? target.anchoredPosition : position) : Vector2.zero;
            // The player moves 240px/s * input with no inertia (8px a frame at full input), so asking for exactly the
            // remaining distance lands on the goal and then stands still. A velocity-damped controller (Steer)
            // overshoots at this step size and the player visibly shakes around the goal.
            Vector2 input = (goal - position) / (240f * deltaTime);
            module.TickGame(deltaTime, Vector2.ClampMagnitude(input, WalkingPace));
        }
    }

    /// <summary>Archery (action key): draw for a moment, then loose when a target will be level with the bow.</summary>
    internal sealed class ArcheryBot : CatalogBot
    {
        private readonly List<ArcheryMinigameModule.TargetSnapshot> targets = new();
        private int holdFrames;
        private bool holding;

        public override string FamilyId => "archery";
        public override string VariantPath => "Assets/07.Datas/Variants/archery-right-shift.asset";
        public override int Variants => 3;

        public override void Step(float deltaTime)
        {
            var module = (ArcheryMinigameModule)Module;
            bool released = false;
            if (holding)
            {
                holdFrames--;
                if (holdFrames <= 0)
                {
                    holding = false;
                    released = true;
                }
            }
            else if (!module.ArrowFlying)
            {
                float drawSeconds = 0.3f + Variant * 0.25f;
                float speed = Mathf.Lerp(ArcheryMinigameModule.MinArrowSpeed, ArcheryMinigameModule.MaxArrowSpeed,
                    Mathf.Clamp01(drawSeconds / ArcheryMinigameModule.MaxChargeSeconds));
                module.CopyTargets(targets);
                foreach (ArcheryMinigameModule.TargetSnapshot target in targets)
                {
                    float flight = Mathf.Abs(module.BowPositionPx.x - target.Position.x) / speed;
                    float y = target.Position.y + target.Velocity.y * (drawSeconds + flight);
                    if (Mathf.Abs(y - module.BowPositionPx.y) < target.Radius * 0.5f)
                    {
                        holding = true;
                        holdFrames = Mathf.RoundToInt(drawSeconds * CatalogVideoRecorder.FramesPerSecond);
                        break;
                    }
                }
            }

            module.TickGame(deltaTime, holding, released);
        }
    }
}
