using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Jump: hop over rocks that roll in from the left. The scene is a world stage (<see cref="MinigameStageLayout"/>)
    /// rendered into the slot by a <see cref="WorldStageHost"/>; every position is in reference pixels
    /// (1 world unit = 100 pixels).
    /// </summary>
    public sealed class JumpMinigameModule : MinigameModuleBase
    {
        private const float ObstacleSpeed = 144f;
        private const float PlayerHomeScaleX = -1f;
        private const float PlayerAirLeanZ = -8f;
        private const float GroundInset = 10f;

        public const float DefaultObstacleSpeed = ObstacleSpeed;

        private sealed class ObstacleState
        {
            public StageSprite Sprite;
            public float Speed;
            public float RollAngle;
        }

        private readonly List<ObstacleState> obstacles = new();
        private readonly JumpMotionModel motion = new();
        private WorldStageHost host;
        private MinigameStageLayout stage;
        private StageSpritePool pool;
        private GameAudioService audioService;
        private Key jumpKey = Key.Numpad0;
        private Sprite normalPlayerSprite;
        private float spawnTimer;
        private float damageFlash;

        public float JumpHeight => motion.Height;
        public bool IsGrounded => motion.IsGrounded;
        public int ActiveObstacleCount => obstacles.Count;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, MinigameStageLayout layout, Key actionKey, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            jumpKey = actionKey;
            audioService = audio;
            normalPlayerSprite = stage.Player.Art;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            RefreshPlayerPosition();
        }

        /// <summary>Where the active rocks are, for bots and tests.</summary>
        public void CopyObstacles(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (ObstacleState obstacle in obstacles)
            {
                into.Add(new StageObjectSnapshot(obstacle.Sprite.Position, new Vector2(obstacle.Speed, 0f)));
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
            motion.Step(deltaTime, jumpPressed);
            if (jumpPressed && wasGrounded)
            {
                audioService?.PlayPlayerAction();
            }

            RefreshPlayerPosition();

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstacle();
                spawnTimer = Random.Range(4f, 6f) * SpawnIntervalScale;
            }

            Rect bounds = host.BoundsPx;
            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ObstacleState obstacle = obstacles[index];
                float deltaX = obstacle.Speed * deltaTime;
                obstacle.Sprite.Position += Vector2.right * deltaX;
                ApplyRollingRotation(obstacle, deltaX);
                if (StageSprite.Overlaps(stage.Player, obstacle.Sprite, 0.78f))
                {
                    ReturnObstacle(index);
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.2f;
                    Context.ApplyDamage(Random.Range(4, 7));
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

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerLook();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = Random.Range(4f, 6f) * SpawnIntervalScale;
            SpawnObstacle();
        }

        protected override void OnGameStopped()
        {
            ReturnAllObstacles();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnObstacle()
        {
            if (stage == null || pool == null)
            {
                return;
            }

            StageSprite sprite = pool.Rent();
            float scale = Random.Range(0.85f, 1.2f);
            sprite.Scale = Vector2.one * scale;
            sprite.RotationZ = 0f;
            Rect bounds = host.BoundsPx;
            sprite.Position = new Vector2(bounds.xMin - 50f, bounds.yMin + sprite.SizePx.y * scale * 0.5f + 4f);
            sprite.SetArt(stage.SpawnTemplate.Art, new Color(1f, 0.71f, 0.28f));
            obstacles.Add(new ObstacleState { Sprite = sprite, Speed = ObstacleSpeed * ObjectSpeedScale, RollAngle = 0f });
            audioService?.PlayJumpRockRoll();
        }

        private static void ApplyRollingRotation(ObstacleState obstacle, float deltaX)
        {
            if (obstacle?.Sprite == null || deltaX <= 0f)
            {
                return;
            }

            float radius = Mathf.Max(8f, obstacle.Sprite.SizePx.y * Mathf.Abs(obstacle.Sprite.Scale.y) * 0.5f);
            obstacle.RollAngle -= (deltaX / radius) * Mathf.Rad2Deg;
            obstacle.Sprite.RotationZ = obstacle.RollAngle;
        }

        private void RefreshPlayerPosition()
        {
            if (stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            float baseY = bounds.yMin + stage.Player.SizePx.y * 0.5f + 4f;
            stage.Player.Position = new Vector2(0f, baseY + motion.Height);
            stage.Player.Scale = new Vector2(PlayerHomeScaleX, 1f);
            stage.Player.RotationZ = motion.IsGrounded ? 0f : PlayerAirLeanZ;

            // The ground line hugs the bottom edge, whatever the play area's size is.
            if (stage.Ground != null)
            {
                stage.Ground.Position = new Vector2(0f, bounds.yMin + GroundInset);
            }
        }

        private void RefreshPlayerLook()
        {
            Sprite sprite = damageFlash > 0f && stage.PlayerHitSprite != null ? stage.PlayerHitSprite : normalPlayerSprite;
            stage.Player.SetArt(sprite, damageFlash > 0f ? new Color(1f, 0.28f, 0.36f) : Color.white);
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
