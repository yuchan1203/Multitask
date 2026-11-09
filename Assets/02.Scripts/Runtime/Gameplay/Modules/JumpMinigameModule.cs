using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Jump: a blob runs across a meadow and hops over the spikes that slide in from the left; a coin now and then
    /// floats above a spike and gives one point of health back when the jump catches it. The scene is a world stage
    /// (<see cref="MinigameStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels). The ground tiles and hill layers scroll to the right at
    /// different speeds, so the blob looks like it is running left.
    /// </summary>
    public sealed class JumpMinigameModule : MinigameModuleBase
    {
        private const float ObstacleSpeed = 144f;
        private const float PlayerHomeScaleX = -1f;
        private const float PlayerAirLeanZ = -6f;
        private const float BaseGroundSurfacePx = 44f;
        private const float BaseGroundTilePx = 56f;
        private const float BaseFeetSinkPx = 3f;
        /// <summary>How far the spike sinks into the ground so its base is hidden behind the grass (before the zoom).</summary>
        private const float BaseSpikeSinkPx = 8f;
        private const float RunFrameSeconds = 0.04f;
        private const float DustSeconds = 0.4f;
        private static readonly Color DustColor = new(1f, 1f, 1f, 0.8f);
        private static readonly Color CoinDustColor = new(1f, 0.85f, 0.25f, 0.95f);

        public const float DefaultObstacleSpeed = ObstacleSpeed;

        private sealed class ObstacleState
        {
            public StageSprite Sprite;
            public float Speed;
        }

        private sealed class CoinState
        {
            public StageSprite Sprite;
            public float BaseY;
            public float Age;
        }

        private sealed class Dust
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float Age;
            public float StartSizePx;
            public Color Color;
        }

        private readonly List<ObstacleState> obstacles = new();
        private readonly List<CoinState> coins = new();
        private readonly List<StageSprite> groundTiles = new();
        private readonly List<StageSprite> layerCopies = new();
        private readonly List<float> layerOffsets = new();
        private readonly List<Dust> dusts = new();
        private JumpMotionModel motion = new();
        private WorldStageHost host;
        private MinigameStageLayout stage;
        private StageSpritePool pool;
        private StageSpritePool coinPool;
        private StageSpritePool groundPool;
        private StageSpritePool dustPool;
        private GameAudioService audioService;
        private Key jumpKey = Key.Numpad0;
        private Sprite normalPlayerSprite;
        private float spawnTimer;
        /// <summary>Seconds until the next coin appears, or below zero when none is planned; always set halfway between two spikes.</summary>
        private float coinTimer = -1f;
        private float damageFlash;
        private float runTimer;
        private float previousHeight;
        private Rect laidOutBounds;

        public float JumpHeight => motion.Height;
        public bool IsGrounded => motion.IsGrounded;
        public int ActiveObstacleCount => obstacles.Count;
        public int ActiveCoinCount => coins.Count;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, MinigameStageLayout layout, Key actionKey, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            // Zoom everything but the hills; the base sizes live in the prefab.
            float zoom = Zoom;
            stage.Player.SizePx *= zoom;
            stage.SpawnTemplate.SizePx *= zoom;
            if (stage.CoinTemplate != null) stage.CoinTemplate.SizePx *= zoom;
            motion = new JumpMotionModel(stage.JumpPower, zoom);
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            coinPool = stage.CoinTemplate != null ? new StageSpritePool(stage.CoinTemplate, stage.transform) : null;
            groundPool = stage.Ground != null ? new StageSpritePool(stage.Ground, stage.transform) : null;
            dustPool = stage.DustTemplate != null ? new StageSpritePool(stage.DustTemplate, stage.transform) : null;
            jumpKey = actionKey;
            audioService = audio;
            normalPlayerSprite = stage.Player.Art;
            BuildParallaxCopies();
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            RefreshPlayerPosition();
        }

        /// <summary>Where the active spikes are, for bots and tests.</summary>
        public void CopyObstacles(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (ObstacleState obstacle in obstacles)
            {
                into.Add(new StageObjectSnapshot(obstacle.Sprite.Position, new Vector2(obstacle.Speed, 0f)));
            }
        }

        /// <summary>Where the active coins are, for bots and tests.</summary>
        public void CopyCoins(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (CoinState coin in coins)
            {
                into.Add(new StageObjectSnapshot(coin.Sprite.Position, new Vector2(TrackSpeed, 0f)));
            }
        }

        public void SpawnObstacleForTest()
        {
            if (Context == null)
            {
                throw new System.InvalidOperationException("Jump module must be initialized before spawning test obstacles.");
            }

            if (stage == null || pool == null)
            {
                throw new System.InvalidOperationException("Jump stage is not configured.");
            }

            SpawnObstacle();
        }

        /// <summary>Puts a coin at the player's x, <paramref name="heightAboveFeetPx"/> above the feet (tests).</summary>
        public void SpawnCoinForTest(float heightAboveFeetPx)
        {
            if (Context == null || stage == null || coinPool == null)
            {
                throw new System.InvalidOperationException("Jump coin is not available.");
            }

            SpawnCoin(stage.Player.Position.x, heightAboveFeetPx);
        }

        private void Update()
        {
            if (HasGameplayInput)
            {
                TickGame(Time.deltaTime, Context.Input.WasKeyPressedThisFrame(jumpKey));
            }
        }

        public void TickGame(float deltaTime, bool jumpPressed)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            bool wasGrounded = motion.IsGrounded;
            previousHeight = motion.Height;
            motion.Step(deltaTime, jumpPressed);
            if (jumpPressed && wasGrounded)
            {
                audioService?.PlayJumpTakeoff();
                BurstDust(FeetPosition(), 4, 1f, DustColor);
            }
            else if (!wasGrounded && motion.IsGrounded)
            {
                audioService?.PlayJumpLand();
                BurstDust(FeetPosition(), 5, 1.2f, DustColor);
            }

            RefreshPlayerPosition();
            runTimer += deltaTime;
            ScrollScenery(deltaTime);
            TickDust(deltaTime);

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstacle();
                spawnTimer = NextSpikeInterval();
                PlanCoin();
            }

            if (coinTimer >= 0f)
            {
                coinTimer -= deltaTime;
                if (coinTimer < 0f)
                {
                    SpawnCoin(host.BoundsPx.xMin - 50f * Zoom, Random.Range(stage.JumpCoinHeightPx.x, stage.JumpCoinHeightPx.y) * Zoom);
                }
            }

            Rect bounds = host.BoundsPx;
            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ObstacleState obstacle = obstacles[index];
                float deltaX = obstacle.Speed * deltaTime;
                obstacle.Sprite.Position += Vector2.right * deltaX;
                if (StageSprite.Overlaps(stage.Player, obstacle.Sprite, stage.JumpSpikeHitForgiveness))
                {
                    BurstDust(obstacle.Sprite.Position, 7, 1.4f, DustColor);
                    ReturnObstacle(index);
                    audioService?.PlayJumpHurdleHit();
                    damageFlash = 0.2f;
                    Context.ApplyDamage(Random.Range(stage.JumpSpikeDamage.x, stage.JumpSpikeDamage.y + 1));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                if (obstacle.Sprite.Position.x > bounds.xMax + 80f)
                {
                    ReturnObstacle(index);
                }
            }

            TickCoins(deltaTime, bounds);
            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerLook();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = NextSpikeInterval();
            SpawnObstacle();
            PlanCoin();
        }

        protected override void OnGameStopped()
        {
            ReturnAllObstacles();
            ReturnAllEffects();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        // ---- Spikes and coins -------------------------------------------------------------------------------

        /// <summary>
        /// Sometimes plans a coin halfway between this spike and the next, never with a spike: it is there for the player who
        /// jumps when nothing forces a jump, to get health back.
        /// </summary>
        private void PlanCoin()
        {
            coinTimer = coinPool != null && Random.value < stage.JumpCoinChance ? spawnTimer * 0.5f : -1f;
        }

        private void SpawnObstacle()
        {
            if (stage == null || pool == null)
            {
                return;
            }

            StageSprite sprite = pool.Rent();
            float scale = Random.Range(stage.JumpSpikeSizeRange.x, stage.JumpSpikeSizeRange.y) * stage.JumpSpikeScale;
            sprite.Scale = Vector2.one * scale;
            sprite.RotationZ = 0f;
            Rect bounds = host.BoundsPx;
            float x = bounds.xMin - 50f * Zoom;
            sprite.Position = new Vector2(x, bounds.yMin + sprite.SizePx.y * scale * 0.5f + FeetOffsetPx - BaseSpikeSinkPx * Zoom);
            sprite.SetArt(stage.SpawnTemplate.Art, Color.white);
            obstacles.Add(new ObstacleState { Sprite = sprite, Speed = TrackSpeed });
        }

        private void SpawnCoin(float x, float heightAboveFeetPx)
        {
            StageSprite sprite = coinPool.Rent();
            Rect bounds = host.BoundsPx;
            float y = bounds.yMin + FeetOffsetPx + heightAboveFeetPx;
            sprite.Position = new Vector2(x, y);
            coins.Add(new CoinState { Sprite = sprite, BaseY = y });
        }

        private void TickCoins(float deltaTime, Rect bounds)
        {
            for (int index = coins.Count - 1; index >= 0; index--)
            {
                CoinState coin = coins[index];
                coin.Age += deltaTime;
                Vector2 position = coin.Sprite.Position;
                position.x += TrackSpeed * deltaTime;
                position.y = coin.BaseY + Mathf.Sin(coin.Age * 4f) * 3f;
                coin.Sprite.Position = position;
                coin.Sprite.Scale = new Vector2(0.6f + 0.4f * Mathf.Abs(Mathf.Cos(coin.Age * 3.5f)), 1f);
                if (StageSprite.Overlaps(stage.Player, coin.Sprite, stage.JumpCoinForgiveness))
                {
                    BurstDust(position, 6, 0.9f, CoinDustColor);
                    ReturnCoin(index);
                    audioService?.PlayJumpCoin();
                    Context.ApplyHeal(stage.JumpCoinHealth);
                    continue;
                }

                if (position.x > bounds.xMax + 60f)
                {
                    ReturnCoin(index);
                }
            }
        }

        private void ReturnCoin(int index)
        {
            if ((uint)index >= (uint)coins.Count)
            {
                return;
            }

            CoinState coin = coins[index];
            coins.RemoveAt(index);
            coinPool.Return(coin.Sprite);
        }

        // ---- Player -----------------------------------------------------------------------------------------

        private void RefreshPlayerPosition()
        {
            if (stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            float baseY = bounds.yMin + stage.Player.SizePx.y * 0.5f + FeetOffsetPx;
            stage.Player.Position = new Vector2(0f, baseY + motion.Height);
            stage.Player.Scale = new Vector2(PlayerHomeScaleX, 1f);
            stage.Player.RotationZ = motion.IsGrounded ? 0f : PlayerAirLeanZ;
            LayoutScenery(bounds);
        }

        private void RefreshPlayerLook()
        {
            Sprite sprite = normalPlayerSprite;
            Sprite[] poses = stage.PlayerSprites;
            if (poses != null && poses.Length >= 3)
            {
                // The last two pictures are the rising and the falling pose; the ones before are the run cycle.
                int runFrames = poses.Length - 2;
                if (!motion.IsGrounded)
                {
                    sprite = motion.Height >= previousHeight ? poses[runFrames] : poses[runFrames + 1];
                }
                else
                {
                    sprite = poses[Mathf.FloorToInt(runTimer / RunFrameSeconds) % runFrames];
                }
            }

            if (damageFlash > 0f && stage.PlayerHitSprite != null)
            {
                sprite = stage.PlayerHitSprite;
            }

            stage.Player.SetArt(sprite, Color.white);
            if (damageFlash > 0f)
            {
                stage.Player.Color = new Color(1f, 0.55f, 0.6f);
            }
        }

        private Vector2 FeetPosition()
        {
            Rect bounds = host.BoundsPx;
            return new Vector2(stage.Player.Position.x, bounds.yMin + FeetOffsetPx);
        }

        // ---- Scenery ----------------------------------------------------------------------------------------

        private float Zoom => stage != null ? Mathf.Max(0.1f, stage.JumpElementScale) : 1f;
        private float GroundSurfacePx => BaseGroundSurfacePx * Zoom;
        private float GroundTilePx => BaseGroundTilePx * Zoom;
        /// <summary>Feet height above the bottom edge: a few pixels below the surface so the blob stands in the grass.</summary>
        private float FeetOffsetPx => GroundSurfacePx - BaseFeetSinkPx * Zoom;
        private float TrackSpeed => stage.JumpScrollSpeedPx * Zoom * ObjectSpeedScale;

        private float NextSpikeInterval()
        {
            return Random.Range(stage.JumpSpikeIntervalSeconds.x, stage.JumpSpikeIntervalSeconds.y) * SpawnIntervalScale;
        }

        private StageSprite[] Layers()
        {
            return stage.ParallaxLayers ?? System.Array.Empty<StageSprite>();
        }

        private void BuildParallaxCopies()
        {
            layerCopies.Clear();
            layerOffsets.Clear();
            foreach (StageSprite layer in Layers())
            {
                if (layer == null)
                {
                    continue;
                }

                GameObject clone = Object.Instantiate(layer.gameObject, stage.transform);
                clone.name = layer.name + "Copy";
                layerCopies.Add(clone.GetComponent<StageSprite>());
                layerOffsets.Add(0f);
            }
        }

        /// <summary>Sizes the hill layers and fills the bottom with ground tiles; redone when the slot is resized.</summary>
        private void LayoutScenery(Rect bounds)
        {
            if (bounds == laidOutBounds || bounds.width <= 0f || bounds.height <= 0f)
            {
                return;
            }

            laidOutBounds = bounds;
            // Hills are 16:9 pictures that cover the whole stage.
            float width = Mathf.Max(bounds.width, bounds.height * 16f / 9f);
            float height = width * 9f / 16f;
            int copyIndex = 0;
            foreach (StageSprite layer in Layers())
            {
                if (layer == null)
                {
                    continue;
                }

                layer.SizePx = new Vector2(width, height);
                layerCopies[copyIndex].SizePx = new Vector2(width, height);
                copyIndex++;
            }

            ApplyLayerPositions(bounds);

            foreach (StageSprite tile in groundTiles)
            {
                groundPool?.Return(tile);
            }

            groundTiles.Clear();
            if (groundPool != null)
            {
                int count = Mathf.CeilToInt(bounds.width / GroundTilePx) + 3;
                for (int index = 0; index < count; index++)
                {
                    StageSprite tile = groundPool.Rent();
                    tile.SizePx = new Vector2(GroundTilePx + 1f, GroundTilePx);
                    tile.Position = new Vector2(bounds.xMin - GroundTilePx + index * GroundTilePx, bounds.yMin + GroundSurfacePx - GroundTilePx * 0.5f);
                    groundTiles.Add(tile);
                }
            }
        }

        private void ScrollScenery(float deltaTime)
        {
            Rect bounds = host.BoundsPx;
            float dx = TrackSpeed * deltaTime;
            float[] speeds = stage.ParallaxSpeedScale;
            for (int index = 0; index < layerOffsets.Count; index++)
            {
                float scale = speeds != null && index < speeds.Length ? speeds[index] : 0.2f;
                layerOffsets[index] += dx * scale;
            }

            ApplyLayerPositions(bounds);

            float span = groundTiles.Count * GroundTilePx;
            foreach (StageSprite tile in groundTiles)
            {
                Vector2 position = tile.Position;
                position.x += dx;
                if (position.x > bounds.xMax + GroundTilePx)
                {
                    position.x -= span;
                }

                tile.Position = position;
            }
        }

        private void ApplyLayerPositions(Rect bounds)
        {
            int copyIndex = 0;
            foreach (StageSprite layer in Layers())
            {
                if (layer == null)
                {
                    continue;
                }

                float width = layer.SizePx.x;
                float y = bounds.yMin + layer.SizePx.y * 0.5f;
                float a = Mathf.Repeat(layerOffsets[copyIndex], width);
                layer.Position = new Vector2(a, y);
                layerCopies[copyIndex].Position = new Vector2(a - width, y);
                copyIndex++;
            }
        }

        // ---- Dust -------------------------------------------------------------------------------------------

        private void BurstDust(Vector2 origin, int count, float strength, Color color)
        {
            if (dustPool == null)
            {
                return;
            }

            for (int index = 0; index < count; index++)
            {
                StageSprite sprite = dustPool.Rent();
                float size = Random.Range(10f, 18f) * strength * Zoom;
                sprite.SizePx = new Vector2(size, size);
                sprite.Position = origin + new Vector2(Random.Range(-8f, 8f), Random.Range(0f, 4f));
                sprite.Color = color;
                dusts.Add(new Dust
                {
                    Sprite = sprite,
                    Velocity = new Vector2(Random.Range(-60f, 60f), Random.Range(14f, 46f)) * strength * Zoom,
                    StartSizePx = size,
                    Color = color
                });
            }
        }

        private void TickDust(float deltaTime)
        {
            for (int index = dusts.Count - 1; index >= 0; index--)
            {
                Dust dust = dusts[index];
                dust.Age += deltaTime;
                float t = dust.Age / DustSeconds;
                if (t >= 1f)
                {
                    dustPool.Return(dust.Sprite);
                    dusts.RemoveAt(index);
                    continue;
                }

                dust.Sprite.Position += dust.Velocity * deltaTime;
                float size = dust.StartSizePx * (1f + t * 0.8f);
                dust.Sprite.SizePx = new Vector2(size, size);
                dust.Sprite.Color = new Color(dust.Color.r, dust.Color.g, dust.Color.b, dust.Color.a * (1f - t));
            }
        }

        private void ReturnAllEffects()
        {
            foreach (Dust dust in dusts)
            {
                dustPool?.Return(dust.Sprite);
            }

            dusts.Clear();
            for (int index = coins.Count - 1; index >= 0; index--)
            {
                ReturnCoin(index);
            }
        }

        private void ReturnObstacle(int index)
        {
            if ((uint)index >= (uint)obstacles.Count)
            {
                return;
            }

            ObstacleState obstacle = obstacles[index];
            obstacles.RemoveAt(index);
            pool.Return(obstacle.Sprite);
        }

        private void ReturnAllObstacles()
        {
            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ReturnObstacle(index);
            }
        }

        private void ResetView()
        {
            ReturnAllObstacles();
            ReturnAllEffects();
            coinTimer = -1f;
            runTimer = 0f;
            previousHeight = 0f;
            laidOutBounds = default;
            for (int index = 0; index < layerOffsets.Count; index++)
            {
                layerOffsets[index] = 0f;
            }

            motion.Reset();
            damageFlash = 0f;
            RefreshPlayerPosition();
            if (stage != null)
            {
                stage.Player.SetArt(normalPlayerSprite, Color.white);
            }
        }
    }
}
