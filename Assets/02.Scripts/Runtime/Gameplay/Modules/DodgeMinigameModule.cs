using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Dodge: slide the player along one edge and keep out of the way of shots that come across the play area. The
    /// scene is a world stage (<see cref="DodgeStageLayout"/>) rendered into the slot by a
    /// <see cref="WorldStageHost"/>; every position is in reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class DodgeMinigameModule : MinigameModuleBase, IStageEffectsTicker
    {
        private const float ProjectileSpeed = 180f;
        private const float HeavyProjectileSpeed = 135f;
        private const float TelegraphSeconds = 50f / 30f;
        /// <summary>Projectile costume points down; +90° Z aims it right for side-axis play (WS/↑↓).</summary>
        private const float SideTravelZDegrees = 90f;
        private const float HeavySpawnChance = 0.25f;
        private const float SpawnAxisInset = 24f;
        private static readonly Color PlayerFallback = new(0.35f, 0.9f, 1f);
        private static readonly Color HitColor = new(1f, 0.3f, 0.4f);

        private sealed class HazardState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float TelegraphRemaining;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
            public bool IsHeavy;
        }

        /// <summary>A short-lived picture (feather, bonk, wind): grows, drifts, spins and fades out. Looks only; never collides.</summary>
        private sealed class FxState
        {
            public StageSprite Sprite;
            public float Age;
            public float Life;
            public Vector2 FromSize;
            public Vector2 ToSize;
            public float Alpha;
            public Vector2 Velocity;
            public float Spin;
        }

        private const int FloorOrder = -50;
        private const int SidewalkOrder = -20;
        private const int GustOrder = 1;
        private const int SparkOrder = 4;
        private const int FeatherOrder = 5;
        private const float NearSidewalkPx = 50f;
        private const float FarSidewalkPx = 16f;
        /// <summary>How close a vehicle may pass beside the chicken, beyond touching, and still count as a near miss.</summary>
        private const float NearMissBandPx = 28f;

        private readonly List<HazardState> hazards = new();
        private readonly List<FxState> effects = new();
        private readonly DodgeMovementModel movement = new();

        private WorldStageHost host;
        private DodgeStageLayout stage;
        private StageSpritePool pool;
        private StageSpritePool fxPool;
        private StageSprite roadSprite;
        private StageSprite sidewalkNear;
        private StageSprite sidewalkFar;
        private Vector2 decorFittedFor;
        private Sprite playerSprite;
        private float effectClock;
        private float lastAxisInput;
        private GameAudioService audioService;
        private bool verticalMovement;
        private float spawnTimer;
        private float damageFlash;
        private Key negativeKey = Key.LeftArrow;
        private Key positiveKey = Key.RightArrow;

        public Vector2 PlayerPosition => stage == null ? Vector2.zero : stage.Player.Position;
        public Vector2 PlayerSizePx => stage == null ? Vector2.zero : stage.Player.SizePx;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalMovement;

        public void ConfigureStage(WorldStageHost stageHost, DodgeStageLayout layout, bool movesVertically, GameAudioService audio,
            Key moveNegative = Key.LeftArrow, Key movePositive = Key.RightArrow)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            fxPool = new StageSpritePool(stage.Player, stage.transform);
            playerSprite = stage.Player.Art;
            verticalMovement = movesVertically;
            audioService = audio;
            negativeKey = moveNegative;
            positiveKey = movePositive;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyOrientation();
            CreateDecor();
        }

        /// <summary>Where the active shots are and how they move, for bots and tests.</summary>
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

            float axis = (Context.Input.IsKeyHeld(positiveKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(negativeKey) ? 1f : 0f);
            lastAxisInput = axis;
            TickGame(Time.deltaTime, verticalMovement ? new Vector2(0f, axis) : new Vector2(axis, 0f));
            TickEffects(Time.deltaTime);
        }

        public void TickGame(float deltaTime, Vector2 input)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            MovePlayer(deltaTime, input);
            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard();
                spawnTimer = Random.Range(1f, 2f) * SpawnIntervalScale;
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
                if (StageSprite.Overlaps(stage.Player, hazard.Sprite, 0.82f))
                {
                    SpawnHitEffects(hazard.IsHeavy);
                    ReturnHazard(index);
                    audioService?.PlayDodgeHit();
                    damageFlash = 0.18f;
                    Context.ApplyDamage(hazard.IsHeavy ? Random.Range(9, 12) : Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                CheckNearMiss(hazard, before);

                Vector2 position = hazard.Sprite.Position;
                if (position.x < bounds.xMin - 100f || position.x > bounds.xMax + 100f ||
                    position.y < bounds.yMin - 100f || position.y > bounds.yMax + 100f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerColor();
        }

        public void SpawnHazardForTest(Vector2 position, Vector2 velocity, bool heavy = false)
        {
            SpawnHazardAt(position, velocity, heavy, 0f);
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 1f * SpawnIntervalScale;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
            ClearEffects();
            movement.Reset();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void MovePlayer(float deltaTime, Vector2 input)
        {
            Rect bounds = host.BoundsPx;
            float moveHalf = MoveAxisHalfExtent();
            Vector2 position = stage.Player.Position;
            if (verticalMovement)
            {
                position.y = movement.Step(position.y, input.y, deltaTime, bounds.yMin + moveHalf, bounds.yMax - moveHalf);
                position.x = bounds.xMax - DepthHalfExtent();
            }
            else
            {
                position.x = movement.Step(position.x, input.x, deltaTime, bounds.xMin + moveHalf, bounds.xMax - moveHalf);
                position.y = bounds.yMin + DepthHalfExtent();
            }

            stage.Player.Position = position;
        }

        private void SpawnHazard()
        {
            Rect bounds = host.BoundsPx;
            bool heavy = Random.value < HeavySpawnChance;
            float speed = (heavy ? HeavyProjectileSpeed : ProjectileSpeed) * ObjectSpeedScale;
            if (verticalMovement)
            {
                SpawnHazardAt(
                    new Vector2(bounds.xMin - 48f, Random.Range(bounds.yMin + SpawnAxisInset, bounds.yMax - SpawnAxisInset)),
                    new Vector2(speed, 0f),
                    heavy,
                    TelegraphSeconds);
            }
            else
            {
                SpawnHazardAt(
                    new Vector2(Random.Range(bounds.xMin + SpawnAxisInset, bounds.xMax - SpawnAxisInset), bounds.yMax + 48f),
                    new Vector2(0f, -speed),
                    heavy,
                    TelegraphSeconds);
            }
        }

        private void SpawnHazardAt(Vector2 startPosition, Vector2 velocity, bool heavy, float telegraphSeconds = 0f)
        {
            if (stage == null || pool == null)
            {
                return;
            }

            StageSprite sprite = pool.Rent();
            bool telegraph = telegraphSeconds > 0f && stage.WarningSprite != null;
            Vector2 warningPosition = startPosition;
            if (telegraph)
            {
                Rect bounds = host.BoundsPx;
                if (velocity.x > 0f) warningPosition.x = bounds.xMin + 24f;
                else if (velocity.x < 0f) warningPosition.x = bounds.xMax - 24f;
                else if (velocity.y > 0f) warningPosition.y = bounds.yMin + 24f;
                else if (velocity.y < 0f) warningPosition.y = bounds.yMax - 24f;
            }

            Sprite activeSprite = heavy ? stage.HeavySprite : stage.SpawnTemplate.Art;
            Vector2 activeSize = heavy ? new Vector2(42f, 42f) : new Vector2(30f, 42f);
            sprite.Position = warningPosition;
            sprite.RotationZ = verticalMovement ? SideTravelZDegrees : 0f;
            sprite.Scale = heavy ? Vector2.one * 1.25f : Vector2.one;
            sprite.SetArt(telegraph ? stage.WarningSprite : activeSprite, heavy ? new Color(1f, 0.7f, 0.25f) : new Color(1f, 0.28f, 0.6f));
            sprite.SizePx = telegraph ? new Vector2(38f, 38f) : activeSize;

            hazards.Add(new HazardState
            {
                Sprite = sprite,
                Velocity = velocity,
                TelegraphRemaining = telegraphSeconds,
                ActiveSprite = activeSprite,
                ActiveSize = activeSize,
                ActiveStartPosition = startPosition,
                IsHeavy = heavy
            });
            if (heavy)
            {
                audioService?.PlayDodgeTruckHorn();
            }
            else
            {
                audioService?.PlayDodgeCarHorn();
            }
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
            movement.Reset();
            damageFlash = 0f;
            ApplyOrientation();
            if (stage != null && host != null)
            {
                Rect bounds = host.BoundsPx;
                stage.Player.Position = verticalMovement
                    ? new Vector2(bounds.xMax - DepthHalfExtent(), 0f)
                    : new Vector2(0f, bounds.yMin + DepthHalfExtent());
            }

            RefreshPlayerColor();
        }

        private void ApplyOrientation()
        {
            if (stage == null)
            {
                return;
            }

            stage.Player.RotationZ = verticalMovement ? SideTravelZDegrees : 0f;
        }

        private void RefreshPlayerColor()
        {
            if (stage == null)
            {
                return;
            }

            bool hit = damageFlash > 0f;
            if (playerSprite != null && stage.PlayerHitSprite != null)
            {
                stage.Player.SetArt(hit ? stage.PlayerHitSprite : playerSprite, Color.white);
                return;
            }

            stage.Player.Color = hit ? HitColor : stage.Player.HasArt ? Color.white : PlayerFallback;
        }

        /// <summary>A vehicle that passes the chicken without touching it, but only just, is a near miss: a streak of wind and a whoosh, no rule change.</summary>
        private void CheckNearMiss(HazardState hazard, Vector2 before)
        {
            Vector2 now = hazard.Sprite.Position;
            Vector2 player = stage.Player.Position;
            bool horizontalTravel = Mathf.Abs(hazard.Velocity.x) > Mathf.Abs(hazard.Velocity.y);
            float alongBefore = horizontalTravel ? before.x - player.x : before.y - player.y;
            float alongNow = horizontalTravel ? now.x - player.x : now.y - player.y;
            if (alongBefore * alongNow > 0f || Mathf.Approximately(alongBefore, alongNow))
            {
                return;
            }

            Vector2 playerSize = Vector2.Scale(stage.Player.SizePx, new Vector2(Mathf.Abs(stage.Player.Scale.x), Mathf.Abs(stage.Player.Scale.y)));
            Vector2 hazardSize = Vector2.Scale(hazard.Sprite.SizePx, new Vector2(Mathf.Abs(hazard.Sprite.Scale.x), Mathf.Abs(hazard.Sprite.Scale.y)));
            float touching = horizontalTravel ? (playerSize.y + hazardSize.y) * 0.5f * 0.82f : (playerSize.x + hazardSize.x) * 0.5f * 0.82f;
            float across = Mathf.Abs(horizontalTravel ? now.y - player.y : now.x - player.x);
            float gap = across - touching;
            if (gap <= 0f || gap > NearMissBandPx)
            {
                return;
            }

            audioService?.PlayDodgeNearMiss();
            Vector2 at = horizontalTravel ? new Vector2(player.x, now.y) : new Vector2(now.x, player.y);
            SpawnFx(stage.GustSprite, at, new Vector2(16f, 40f), new Vector2(20f, 52f), 0.3f, 0.8f, GustOrder, Vector2.zero,
                hazard.Sprite.RotationZ, 0f);
        }

        private void SpawnHitEffects(bool heavy)
        {
            Vector2 at = stage.Player.Position;
            SpawnFx(stage.SparkSprite, at, new Vector2(24f, 24f), heavy ? new Vector2(86f, 86f) : new Vector2(64f, 64f), 0.35f, 1f, SparkOrder,
                Vector2.zero, 0f, 0f);
            int feathers = heavy ? 14 : 9;
            for (int index = 0; index < feathers; index++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(40f, heavy ? 150f : 110f);
                float size = Random.Range(10f, 16f);
                SpawnFx(stage.FeatherSprite, at, new Vector2(size, size), new Vector2(size * 1.1f, size * 1.1f), Random.Range(0.7f, 1.2f), 1f,
                    FeatherOrder, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, Random.Range(0f, 360f), Random.Range(-360f, 360f));
            }
        }

        private void SpawnFx(Sprite art, Vector2 position, Vector2 fromSize, Vector2 toSize, float life, float alpha, int order,
            Vector2 velocity, float rotation, float spin)
        {
            if (art == null || fxPool == null)
            {
                return;
            }

            StageSprite sprite = fxPool.Rent();
            sprite.name = "DodgeFx";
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
                Spin = spin
            });
        }

        /// <summary>Everything that is only for looks: feathers and bonks fading, the chicken waddling, and the road and sidewalks following the slot size.</summary>
        public void TickEffects(float deltaTime)
        {
            if (stage == null)
            {
                return;
            }

            effectClock += deltaTime;
            float waddle = Mathf.Abs(lastAxisInput) > 0.01f ? Mathf.Sin(effectClock * 16f) * 6f : 0f;
            stage.Player.RotationZ = (verticalMovement ? SideTravelZDegrees : 0f) + waddle;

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
                fx.Velocity *= Mathf.Max(0f, 1f - 2.2f * deltaTime);
                fx.Sprite.RotationZ += fx.Spin * deltaTime;
                fx.Sprite.Color = new Color(1f, 1f, 1f, fx.Alpha * (1f - t) * (1f - t * 0.3f));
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
            lastAxisInput = 0f;
            if (stage != null)
            {
                stage.Player.RotationZ = verticalMovement ? SideTravelZDegrees : 0f;
            }
        }

        /// <summary>The road over the whole slot and a pavement at each end of the shots' path; the chicken's side is the wide one.</summary>
        private void CreateDecor()
        {
            if (stage == null || fxPool == null || stage.RoadSprite == null)
            {
                return;
            }

            roadSprite = CreateDecorSprite("DodgeRoad", stage.RoadSprite, FloorOrder);
            sidewalkNear = CreateDecorSprite("DodgeSidewalk", stage.SidewalkSprite, SidewalkOrder);
            sidewalkFar = CreateDecorSprite("DodgeSidewalk", stage.SidewalkSprite, SidewalkOrder);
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

        /// <summary>The size follows the slot, which may only be laid out after setup. The kerb always faces the road.</summary>
        private void TickDecor()
        {
            if (host == null || roadSprite == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            if (bounds.size.sqrMagnitude < 1f || bounds.size == decorFittedFor)
            {
                return;
            }

            decorFittedFor = bounds.size;
            roadSprite.Position = Vector2.zero;
            if (verticalMovement)
            {
                // The shots drive left to right: the lane dashes lie down and the pavements are the left and right edges.
                roadSprite.SizePx = new Vector2(bounds.height * 1.1f, bounds.width * 1.1f);
                roadSprite.RotationZ = 90f;
                if (sidewalkNear != null && sidewalkFar != null)
                {
                    sidewalkNear.SizePx = new Vector2(bounds.height + 30f, NearSidewalkPx);
                    sidewalkFar.SizePx = new Vector2(bounds.height + 30f, FarSidewalkPx);
                    sidewalkNear.Position = new Vector2(bounds.xMax - NearSidewalkPx * 0.5f, 0f);
                    sidewalkFar.Position = new Vector2(bounds.xMin + FarSidewalkPx * 0.5f, 0f);
                    sidewalkNear.RotationZ = 90f;
                    sidewalkFar.RotationZ = 270f;
                }
            }
            else
            {
                roadSprite.SizePx = bounds.size * 1.1f;
                roadSprite.RotationZ = 0f;
                if (sidewalkNear != null && sidewalkFar != null)
                {
                    sidewalkNear.SizePx = new Vector2(bounds.width + 30f, NearSidewalkPx);
                    sidewalkFar.SizePx = new Vector2(bounds.width + 30f, FarSidewalkPx);
                    sidewalkNear.Position = new Vector2(0f, bounds.yMin + NearSidewalkPx * 0.5f);
                    sidewalkFar.Position = new Vector2(0f, bounds.yMax - FarSidewalkPx * 0.5f);
                    sidewalkNear.RotationZ = 0f;
                    sidewalkFar.RotationZ = 180f;
                }
            }
        }

        private float MoveAxisHalfExtent()
        {
            Vector2 size = stage.Player.SizePx;
            return Mathf.Max(size.x, size.y) * 0.5f;
        }

        private float DepthHalfExtent()
        {
            Vector2 size = stage.Player.SizePx;
            return Mathf.Min(size.x, size.y) * 0.5f + 4f;
        }

        private static void ActivateHazard(HazardState hazard)
        {
            hazard.Sprite.Position = hazard.ActiveStartPosition;
            hazard.Sprite.SizePx = hazard.ActiveSize;
            hazard.Sprite.SetArt(hazard.ActiveSprite, hazard.IsHeavy ? new Color(1f, 0.7f, 0.25f) : new Color(1f, 0.28f, 0.6f));
        }
    }
}
