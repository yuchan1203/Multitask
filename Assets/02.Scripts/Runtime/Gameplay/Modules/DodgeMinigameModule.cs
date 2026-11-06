using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Dodge: slide the player along one edge and keep out of the way of shots that come across the play area. The
    /// scene is a world stage (<see cref="MinigameStageLayout"/>) rendered into the slot by a
    /// <see cref="WorldStageHost"/>; every position is in reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class DodgeMinigameModule : MinigameModuleBase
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

        private readonly List<HazardState> hazards = new();
        private readonly DodgeMovementModel movement = new();

        private WorldStageHost host;
        private MinigameStageLayout stage;
        private StageSpritePool pool;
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

        public void ConfigureStage(WorldStageHost stageHost, MinigameStageLayout layout, bool movesVertically, GameAudioService audio,
            Key moveNegative = Key.LeftArrow, Key movePositive = Key.RightArrow)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            verticalMovement = movesVertically;
            audioService = audio;
            negativeKey = moveNegative;
            positiveKey = movePositive;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyOrientation();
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
            TickGame(Time.deltaTime, verticalMovement ? new Vector2(0f, axis) : new Vector2(axis, 0f));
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

                hazard.Sprite.Position += hazard.Velocity * deltaTime;
                if (StageSprite.Overlaps(stage.Player, hazard.Sprite, 0.82f))
                {
                    ReturnHazard(index);
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.18f;
                    Context.ApplyDamage(hazard.IsHeavy ? Random.Range(9, 12) : Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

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
            audioService?.PlayAvoidObjectSpawn();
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

            stage.Player.Color = damageFlash > 0f ? HitColor : stage.Player.HasArt ? Color.white : PlayerFallback;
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
