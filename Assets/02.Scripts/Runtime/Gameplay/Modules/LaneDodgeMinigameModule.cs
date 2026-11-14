using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Lane dodge: hop between five lanes while arrows cross the board. The scene is a world stage
    /// (<see cref="LaneDodgeStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class LaneDodgeMinigameModule : MinigameModuleBase, IStageEffectsTicker
    {
        private const float SpawnIntervalMin = 1f;
        private const float SpawnIntervalMax = 2f;
        private const float HazardSpeed = 120f;
        private const float TelegraphSeconds = 50f / 30f;
        /// <summary>Lane hazard costume points up; +90° CCW offset aligns imported sprite with travel axis.</summary>
        private const float ArrowUpZDegrees = 90f;
        private const float ArrowDownZDegrees = 270f;
        private const float ArrowRightZDegrees = 0f;
        private const float ArrowLeftZDegrees = 180f;
        private const float WarningRotationZDegrees = 0f;
        /// <summary>Lane center positions from lane-background.svg viewBox width 479.</summary>
        private static readonly float[] LaneCenterFractions = { 54.3f / 479f, 146.9f / 479f, 239.5f / 479f, 332.1f / 479f, 420.7f / 479f };
        private const float VerticalLaneSpan = 380f;
        private static readonly Vector2 HazardSize = new(34f, 46f);
        private static readonly Vector2 WarningSize = new(38f, 38f);

        private sealed class HazardState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float TelegraphRemaining;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public Sprite ActiveSprite;
        }

        /// <summary>A short-lived picture (dust, spark, gust, a stuck arrow): grows, drifts, wobbles and fades out. Looks only; never collides.</summary>
        private sealed class FxState
        {
            public StageSprite Sprite;
            public float Age;
            public float Life;
            public Vector2 FromSize;
            public Vector2 ToSize;
            public float Alpha;
            public Vector2 Velocity;
            public float BaseRotation;
            public float Wobble;
            /// <summary>0 fades smoothly from the start; otherwise the share of the life it stays fully visible first.</summary>
            public float FadeFrom;
        }

        private const int DustOrder = 1;
        private const int ArrowOrder = 2;
        private const int SparkOrder = 4;
        private const int FloorOrder = -50;
        private const int WallOrder = -20;
        private const float WallThicknessPx = 28f;
        private const float WallStickInsetPx = 12f;

        private readonly List<HazardState> hazards = new();
        private readonly List<FxState> effects = new();
        private readonly LaneGridModel lane = new();
        private WorldStageHost host;
        private LaneDodgeStageLayout stage;
        private StageSpritePool pool;
        private StageSpritePool fxPool;
        private StageSprite floorSprite;
        private StageSprite wallNear;
        private StageSprite wallFar;
        private Vector2 decorFittedFor;
        private float effectClock;
        private GameAudioService audioService;
        private Key leftKey = Key.A;
        private Key rightKey = Key.D;
        private bool verticalControl;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;
        private Sprite playerSprite;
        private float horizontalLaneSpan = 500f;

        public int CurrentLane => lane.CurrentLane;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public float PlayerZRotation => stage == null ? 0f : stage.Player.RotationZ;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, LaneDodgeStageLayout layout, Key moveNegative, Key movePositive, bool vertical,
            GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            fxPool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            leftKey = moveNegative;
            rightKey = movePositive;
            verticalControl = vertical;
            audioService = audio;
            playerSprite = stage.Player.Art;
            horizontalLaneSpan = stage.Board.SizePx.x;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyShape();
            RefreshPlayerVisual();
            RefreshPlayerPosition();
            CreateDecor();
        }

        /// <summary>Where the lane's centre is across the play area (x for the AD variant, y for the WS one), for bots and tests.</summary>
        public float LaneCenterPx(int laneIndex) => LaneAxisPosition(laneIndex);

        public void CopyHazards(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (HazardState hazard in hazards)
            {
                into.Add(new StageObjectSnapshot(hazard.Sprite.Position, hazard.Velocity));
            }
        }

        private void Update()
        {
            if (!HasGameplayInput)
            {
                return;
            }

            int direction = Context.Input.WasKeyPressedThisFrame(leftKey) ? -1 :
                Context.Input.WasKeyPressedThisFrame(rightKey) ? 1 : 0;
            TickGame(Time.deltaTime, direction);
            TickEffects(Time.deltaTime);
        }

        public void TickGame(float deltaTime, int direction)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            inputCooldown = Mathf.Max(0f, inputCooldown - deltaTime);
            if (direction != 0 && inputCooldown <= 0f)
            {
                Vector2 previousPosition = stage.Player.Position;
                if (lane.Move(direction))
                {
                    inputCooldown = 0.2f;
                    RefreshPlayerPosition();
                    audioService?.PlayLaneMove();
                    SpawnFx(stage.DustSprite, previousPosition, new Vector2(14f, 14f), new Vector2(38f, 38f), 0.45f, 0.75f, DustOrder,
                        Vector2.zero, 0f, 0f, 0f);
                }
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard(Random.Range(0, LaneGridModel.LaneCount), Random.value < 0.5f);
                spawnTimer = Random.Range(SpawnIntervalMin, SpawnIntervalMax) * SpawnIntervalScale;
            }

            Rect bounds = host.BoundsPx;
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                if (hazard.TelegraphRemaining > 0f)
                {
                    hazard.TelegraphRemaining = Mathf.Max(0f, hazard.TelegraphRemaining - deltaTime);
                    float phase = Mathf.PingPong(hazard.TelegraphRemaining * 8f, 1f);
                    hazard.Sprite.Color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    if (hazard.TelegraphRemaining <= 0f)
                    {
                        ActivateHazard(hazard);
                    }

                    continue;
                }

                Vector2 before = hazard.Sprite.Position;
                hazard.Sprite.Position += hazard.Velocity * deltaTime;
                if (StageSprite.Overlaps(stage.Player, hazard.Sprite, 0.78f))
                {
                    SpawnHitEffects();
                    ReturnHazard(index);
                    audioService?.PlayLaneHit();
                    damageFlash = 0.18f;
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                CheckNearMiss(hazard, before);
                if (TryStickInWall(hazard, bounds))
                {
                    ReturnHazard(index);
                    continue;
                }

                Vector2 position = hazard.Sprite.Position;
                if (position.x < bounds.xMin - 70f || position.x > bounds.xMax + 70f ||
                    position.y < bounds.yMin - 70f || position.y > bounds.yMax + 70f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerVisual();
        }

        public void SpawnHazardForTest(int laneIndex, bool fromNegativeEdge = true)
        {
            if (Context == null)
            {
                throw new System.InvalidOperationException("Lane dodge module must be initialized before spawning test hazards.");
            }

            SpawnHazard(Mathf.Clamp(laneIndex, 0, LaneGridModel.LaneCount - 1), fromNegativeEdge);
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = SpawnIntervalMin * SpawnIntervalScale;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
            ClearEffects();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnHazard(int laneIndex, bool fromNegativeEdge)
        {
            if (stage == null || pool == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            Vector2 startPosition;
            Vector2 velocity;
            Vector2 warningPosition;
            float rotationZ;
            if (verticalControl)
            {
                float laneY = LaneAxisPosition(laneIndex);
                if (fromNegativeEdge)
                {
                    startPosition = new Vector2(bounds.xMin - 45f, laneY);
                    velocity = new Vector2(HazardSpeed, 0f);
                    warningPosition = new Vector2(bounds.xMin + 24f, laneY);
                    rotationZ = ArrowRightZDegrees;
                }
                else
                {
                    startPosition = new Vector2(bounds.xMax + 45f, laneY);
                    velocity = new Vector2(-HazardSpeed, 0f);
                    warningPosition = new Vector2(bounds.xMax - 24f, laneY);
                    rotationZ = ArrowLeftZDegrees;
                }
            }
            else
            {
                float laneX = LaneAxisPosition(laneIndex);
                if (fromNegativeEdge)
                {
                    startPosition = new Vector2(laneX, bounds.yMax + 45f);
                    velocity = new Vector2(0f, -HazardSpeed);
                    warningPosition = new Vector2(laneX, bounds.yMax - 24f);
                    rotationZ = ArrowDownZDegrees;
                }
                else
                {
                    startPosition = new Vector2(laneX, bounds.yMin - 45f);
                    velocity = new Vector2(0f, HazardSpeed);
                    warningPosition = new Vector2(laneX, bounds.yMin + 24f);
                    rotationZ = ArrowUpZDegrees;
                }
            }

            SpawnHazardAt(startPosition, velocity * ObjectSpeedScale, warningPosition, rotationZ, TelegraphSeconds);
        }

        private void SpawnHazardAt(Vector2 startPosition, Vector2 velocity, Vector2 warningPosition, float rotationZ, float telegraphSeconds)
        {
            StageSprite sprite = pool.Rent();
            bool telegraph = telegraphSeconds > 0f && stage.WarningSprite != null;
            Sprite activeSprite = stage.SpawnTemplate.Art;
            sprite.Position = telegraph ? warningPosition : startPosition;
            sprite.SizePx = telegraph ? WarningSize : HazardSize;
            sprite.RotationZ = telegraph ? WarningRotationZDegrees : rotationZ;
            sprite.SetArt(telegraph ? stage.WarningSprite : activeSprite, new Color(1f, 0.28f, 0.6f));

            hazards.Add(new HazardState
            {
                Sprite = sprite,
                Velocity = velocity,
                TelegraphRemaining = telegraph ? telegraphSeconds : 0f,
                ActiveStartPosition = startPosition,
                ActiveRotationZ = rotationZ,
                ActiveSprite = activeSprite
            });
            audioService?.PlayLaneArrowWarning();
        }

        private float LaneAxisPosition(int laneIndex)
        {
            int clamped = Mathf.Clamp(laneIndex, 0, LaneCenterFractions.Length - 1);
            float fraction = LaneCenterFractions[clamped];
            float span = verticalControl ? VerticalLaneSpan : horizontalLaneSpan;
            return (fraction - 0.5f) * span;
        }

        private void RefreshPlayerPosition()
        {
            if (stage == null)
            {
                return;
            }

            stage.Player.Position = verticalControl
                ? new Vector2(0f, LaneAxisPosition(lane.CurrentLane))
                : new Vector2(LaneAxisPosition(lane.CurrentLane), 0f);
        }

        /// <summary>The WS variant turns the board and the player on their side.</summary>
        private void ApplyShape()
        {
            if (stage == null)
            {
                return;
            }

            if (verticalControl)
            {
                stage.Board.SizePx = stage.VerticalBoardSizePx;
                stage.Board.RotationZ = 90f;
                stage.Player.SizePx = stage.VerticalPlayerSizePx;
            }

            stage.Player.RotationZ = 0f;
        }

        private void RefreshPlayerVisual()
        {
            if (stage == null)
            {
                return;
            }

            bool hit = damageFlash > 0f;
            Sprite sprite = hit && stage.PlayerHitSprite != null ? stage.PlayerHitSprite : playerSprite;
            Color fallback = hit ? new Color(1f, 0.28f, 0.36f) : verticalControl ? new Color(0.95f, 0.35f, 1f) : new Color(0.35f, 0.9f, 1f);
            stage.Player.SetArt(sprite, fallback);
        }

        private void ReturnHazard(int index)
        {
            if ((uint)index >= (uint)hazards.Count)
            {
                return;
            }

            HazardState hazard = hazards[index];
            hazards.RemoveAt(index);
            pool.Return(hazard.Sprite);
        }

        private void ReturnAllHazards()
        {
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                ReturnHazard(index);
            }
        }

        private void ResetView()
        {
            ReturnAllHazards();
            ClearEffects();
            lane.Reset();
            damageFlash = 0f;
            inputCooldown = 0f;
            ApplyShape();
            RefreshPlayerPosition();
            RefreshPlayerVisual();
        }

        /// <summary>An arrow that crosses the player's row one lane over is a near miss: a streak of wind and a whoosh, no rule change.</summary>
        private void CheckNearMiss(HazardState hazard, Vector2 before)
        {
            Vector2 now = hazard.Sprite.Position;
            Vector2 player = stage.Player.Position;
            float alongBefore = verticalControl ? before.x - player.x : before.y - player.y;
            float alongNow = verticalControl ? now.x - player.x : now.y - player.y;
            if (alongBefore * alongNow > 0f || Mathf.Approximately(alongBefore, alongNow))
            {
                return;
            }

            float spacing = Mathf.Abs(LaneAxisPosition(1) - LaneAxisPosition(0));
            float across = Mathf.Abs(verticalControl ? now.y - player.y : now.x - player.x);
            if (across < spacing * 0.5f || across > spacing * 1.5f)
            {
                return;
            }

            audioService?.PlayLaneNearMiss();
            Vector2 at = verticalControl ? new Vector2(player.x, now.y) : new Vector2(now.x, player.y);
            SpawnFx(stage.GustSprite, at, new Vector2(40f, 16f), new Vector2(52f, 20f), 0.3f, 0.85f, SparkOrder, Vector2.zero,
                hazard.ActiveRotationZ, 0f, 0f);
        }

        /// <summary>
        /// An arrow that reaches the wall it flies towards sticks in it: it is replaced by a still, quivering copy that fades.
        /// Only the far wall counts, so an arrow just spawned outside the near edge is left alone.
        /// </summary>
        private bool TryStickInWall(HazardState hazard, Rect bounds)
        {
            if (stage.SpawnTemplate.Art == null)
            {
                return false;
            }

            Vector2 position = hazard.Sprite.Position;
            Vector2 velocity = hazard.Velocity;
            bool horizontal = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y);
            bool reached = horizontal
                ? (velocity.x > 0f ? position.x > bounds.xMax - WallStickInsetPx : position.x < bounds.xMin + WallStickInsetPx)
                : (velocity.y > 0f ? position.y > bounds.yMax - WallStickInsetPx : position.y < bounds.yMin + WallStickInsetPx);
            if (!reached)
            {
                return false;
            }

            audioService?.PlayLaneArrowStick();
            SpawnFx(stage.SpawnTemplate.Art, position, HazardSize, HazardSize, 0.9f, 1f, ArrowOrder, Vector2.zero,
                hazard.ActiveRotationZ, 7f, 0.55f);
            return true;
        }

        private void SpawnHitEffects()
        {
            Vector2 at = stage.Player.Position;
            SpawnFx(stage.SparkSprite, at, new Vector2(24f, 24f), new Vector2(68f, 68f), 0.35f, 1f, SparkOrder, Vector2.zero, 0f, 0f, 0f);
            for (int index = 0; index < 4; index++)
            {
                Vector2 offset = new(Random.Range(-14f, 14f), Random.Range(-12f, 12f));
                float size = Random.Range(10f, 16f);
                SpawnFx(stage.DustSprite, at + offset, new Vector2(size, size), new Vector2(size * 2.2f, size * 2.2f),
                    Random.Range(0.4f, 0.65f), 0.7f, DustOrder, new Vector2(Random.Range(-18f, 18f), Random.Range(8f, 26f)), 0f, 0f, 0f);
            }
        }

        private void SpawnFx(Sprite art, Vector2 position, Vector2 fromSize, Vector2 toSize, float life, float alpha, int order,
            Vector2 velocity, float rotation, float wobble, float fadeFrom)
        {
            if (art == null || fxPool == null)
            {
                return;
            }

            StageSprite sprite = fxPool.Rent();
            sprite.name = "LaneFx";
            sprite.Renderer.sortingOrder = order;
            sprite.SetArt(art, Color.white);
            sprite.SizePx = fromSize;
            sprite.Position = position;
            sprite.RotationZ = rotation;
            sprite.Color = new Color(1f, 1f, 1f, alpha);
            effects.Add(new FxState
            {
                Sprite = sprite,
                Life = Mathf.Max(0.05f, life),
                FromSize = fromSize,
                ToSize = toSize,
                Alpha = alpha,
                Velocity = velocity,
                BaseRotation = rotation,
                Wobble = wobble,
                FadeFrom = fadeFrom
            });
        }

        /// <summary>Everything that is only for looks: dust, sparks, wind and stuck arrows fading, and the floor and walls following the slot size.</summary>
        public void TickEffects(float deltaTime)
        {
            if (stage == null)
            {
                return;
            }

            effectClock += deltaTime;
            for (int index = effects.Count - 1; index >= 0; index--)
            {
                FxState fx = effects[index];
                fx.Age += deltaTime;
                float t = fx.Age / fx.Life;
                if (t >= 1f)
                {
                    effects.RemoveAt(index);
                    fxPool.Return(fx.Sprite);
                    continue;
                }

                float eased = 1f - (1f - t) * (1f - t);
                fx.Sprite.SizePx = Vector2.Lerp(fx.FromSize, fx.ToSize, eased);
                fx.Sprite.Position += fx.Velocity * deltaTime;
                if (fx.Wobble > 0f)
                {
                    fx.Sprite.RotationZ = fx.BaseRotation + Mathf.Sin(fx.Age * 48f) * fx.Wobble * (1f - t);
                }

                float fade = fx.FadeFrom > 0f
                    ? 1f - Mathf.Clamp01((t - fx.FadeFrom) / (1f - fx.FadeFrom))
                    : (1f - t) * (1f - t * 0.3f);
                fx.Sprite.Color = new Color(1f, 1f, 1f, fx.Alpha * fade);
            }

            TickDecor();
        }

        private void ClearEffects()
        {
            for (int index = effects.Count - 1; index >= 0; index--)
            {
                fxPool?.Return(effects[index].Sprite);
            }

            effects.Clear();
        }

        /// <summary>The stone floor over the whole slot and a wall at each end of the lanes (the sides the arrows come from).</summary>
        private void CreateDecor()
        {
            if (stage == null || fxPool == null)
            {
                return;
            }

            floorSprite = CreateDecorSprite("LaneFloor", stage.FloorSprite, FloorOrder);
            wallNear = CreateDecorSprite("LaneWall", stage.WallSprite, WallOrder);
            wallFar = CreateDecorSprite("LaneWall", stage.WallSprite, WallOrder);
        }

        private StageSprite CreateDecorSprite(string spriteName, Sprite art, int order)
        {
            if (art == null)
            {
                return null;
            }

            StageSprite layer = fxPool.Rent();
            layer.name = spriteName;
            layer.Renderer.sortingOrder = order;
            layer.SetArt(art, Color.white);
            layer.Stretch = true;
            return layer;
        }

        /// <summary>The size follows the slot, which may only be laid out after setup. The wall's lit edge always faces the lanes.</summary>
        private void TickDecor()
        {
            if (host == null || (floorSprite == null && wallNear == null))
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            if (bounds.size.sqrMagnitude < 1f || bounds.size == decorFittedFor)
            {
                return;
            }

            decorFittedFor = bounds.size;
            if (floorSprite != null)
            {
                floorSprite.SizePx = bounds.size * 1.1f;
                floorSprite.Position = Vector2.zero;
            }

            if (wallNear == null || wallFar == null)
            {
                return;
            }

            if (verticalControl)
            {
                // Arrows fly left and right: the walls are the left and right edges, their lit edge turned towards the middle.
                Vector2 size = new(bounds.height + 30f, WallThicknessPx);
                float x = bounds.width * 0.5f - WallThicknessPx * 0.5f;
                wallNear.SizePx = size;
                wallFar.SizePx = size;
                wallNear.Position = new Vector2(-x, 0f);
                wallFar.Position = new Vector2(x, 0f);
                wallNear.RotationZ = 270f;
                wallFar.RotationZ = 90f;
            }
            else
            {
                Vector2 size = new(bounds.width + 30f, WallThicknessPx);
                float y = bounds.height * 0.5f - WallThicknessPx * 0.5f;
                wallNear.SizePx = size;
                wallFar.SizePx = size;
                wallNear.Position = new Vector2(0f, -y);
                wallFar.Position = new Vector2(0f, y);
                wallNear.RotationZ = 0f;
                wallFar.RotationZ = 180f;
            }
        }

        private static void ActivateHazard(HazardState hazard)
        {
            hazard.Sprite.Position = hazard.ActiveStartPosition;
            hazard.Sprite.SizePx = HazardSize;
            hazard.Sprite.RotationZ = hazard.ActiveRotationZ;
            hazard.Sprite.SetArt(hazard.ActiveSprite, new Color(1f, 0.28f, 0.6f));
        }
    }
}
