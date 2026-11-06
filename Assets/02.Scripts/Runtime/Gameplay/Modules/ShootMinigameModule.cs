using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Shoot: slide a ship along one edge; it fires by itself, and the player shoots meteors before they reach the
    /// other side. The scene is a world stage (<see cref="MinigameStageLayout"/>) rendered into the slot by a
    /// <see cref="WorldStageHost"/>; every position is in reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class ShootMinigameModule : MinigameModuleBase
    {
        private const float PlayerInputGain = 2f;
        private const float BeamFireInterval = 0.4f;
        private const float BeamSpawnOffset = 36f;
        private const float TravelSpeedScale = 1.5f;
        private const float BeamSpeed = 360f * TravelSpeedScale;
        private const float MeteorSpeed = 60f * TravelSpeedScale;
        private const float MeteorTelegraphSeconds = 0.72f;
        private const float MeteorSpawnOffset = 12f;
        private const float PlayerEdgeInset = 0.5f;
        private const float PlayerMoveHalfExtent = 0.5f;
        private const float EdgeSafetyPadding = 4f;
        /// <summary>Beam/player costume points up; +90° Z aims left, -90° aims right.</summary>
        private const float BeamUpZDegrees = 0f;
        private const float BeamLeftZDegrees = 90f;
        /// <summary>WS meteors travel left→right; sprite faces travel at +90° Z.</summary>
        private const float MeteorVerticalZDegrees = BeamLeftZDegrees;
        private const float PlayerVerticalZDegrees = 90f;
        private static readonly Color PlayerFallback = new(0.35f, 0.9f, 1f);

        private sealed class MovingObject
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public float TelegraphRemaining;
        }

        private readonly List<MovingObject> shots = new();
        private readonly List<MovingObject> targets = new();
        private readonly DodgeMovementModel movement = new();
        private WorldStageHost host;
        private MinigameStageLayout stage;
        private StageSpritePool shotPool;
        private StageSpritePool targetPool;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private bool verticalControl;
        private Sprite normalPlayerSprite;
        private float shotTimer;
        private float targetTimer;
        private float damageFlash;
        private int destroyedTargets;

        public int DestroyedTargets => destroyedTargets;
        public int ActiveShotCount => shots.Count;
        public int ActiveTargetCount => targets.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public Vector2 PlayerPosition => stage == null ? Vector2.zero : stage.Player.Position;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;

        public void ConfigureStage(WorldStageHost stageHost, MinigameStageLayout layout, Key negative, Key positive, bool vertical,
            GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            shotPool = new StageSpritePool(stage.ShotTemplate, stage.transform);
            targetPool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            leftKey = negative;
            rightKey = positive;
            verticalControl = vertical;
            audioService = audio;
            normalPlayerSprite = stage.Player.Art;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyPlayerOrientation();
        }

        /// <summary>Where the active meteors are and how they move, for bots and tests.</summary>
        public void CopyTargets(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (MovingObject target in targets)
            {
                into.Add(new StageObjectSnapshot(target.Sprite.Position, target.Velocity));
            }
        }

        /// <summary>Where the active shots are, for tests.</summary>
        public void CopyShots(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (MovingObject shot in shots)
            {
                into.Add(new StageObjectSnapshot(shot.Sprite.Position, shot.Velocity));
            }
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || stage == null || host == null) return;
            Rect bounds = host.BoundsPx;
            StageSprite player = stage.Player;
            Vector2 size = player.SizePx;
            Vector2 position = player.Position;
            float lower = verticalControl
                ? bounds.yMin + size.y * PlayerMoveHalfExtent + EdgeSafetyPadding
                : bounds.xMin + size.x * PlayerMoveHalfExtent + EdgeSafetyPadding;
            float upper = verticalControl
                ? bounds.yMax - size.y * PlayerMoveHalfExtent - EdgeSafetyPadding
                : bounds.xMax - size.x * PlayerMoveHalfExtent - EdgeSafetyPadding;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper, PlayerInputGain);
            if (verticalControl)
            {
                position.x = bounds.xMax - size.x * PlayerEdgeInset - EdgeSafetyPadding;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + size.y * PlayerEdgeInset + EdgeSafetyPadding;
            }

            player.Position = position;
            ApplyPlayerOrientation();

            shotTimer -= deltaTime;
            targetTimer -= deltaTime;
            if (shotTimer <= 0f)
            {
                Vector2 direction = verticalControl ? Vector2.left : Vector2.up;
                float beamRotation = verticalControl ? BeamLeftZDegrees : BeamUpZDegrees;
                Spawn(shotPool, shots, player.Position + direction * BeamSpawnOffset, direction * BeamSpeed, beamRotation);
                shotTimer = BeamFireInterval;
                audioService?.PlayShootLaser();
            }

            if (targetTimer <= 0f)
            {
                Vector2 spawn = verticalControl
                    ? new Vector2(bounds.xMin - MeteorSpawnOffset, Random.Range(bounds.yMin + MeteorSpawnOffset, bounds.yMax - MeteorSpawnOffset))
                    : new Vector2(Random.Range(bounds.xMin + MeteorSpawnOffset, bounds.xMax - MeteorSpawnOffset), bounds.yMax + MeteorSpawnOffset);
                Vector2 velocity = (verticalControl ? Vector2.right : Vector2.down) * (MeteorSpeed * ObjectSpeedScale);
                float meteorRotation = verticalControl ? MeteorVerticalZDegrees : BeamUpZDegrees;
                Spawn(targetPool, targets, spawn, velocity, meteorRotation, stage.WarningSprite, MeteorTelegraphSeconds);
                targetTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
                audioService?.PlayTargetObjectSpawn();
            }

            MoveAll(shots, deltaTime);
            MoveAll(targets, deltaTime);
            for (int targetIndex = targets.Count - 1; targetIndex >= 0; targetIndex--)
            {
                MovingObject target = targets[targetIndex];
                if (target.TelegraphRemaining > 0f) continue;
                bool destroyed = false;
                for (int shotIndex = shots.Count - 1; shotIndex >= 0; shotIndex--)
                {
                    if (!StageSprite.Overlaps(target.Sprite, shots[shotIndex].Sprite, 0.75f)) continue;
                    Return(shotPool, shots, shotIndex);
                    Return(targetPool, targets, targetIndex);
                    destroyedTargets++;
                    destroyed = true;
                    audioService?.PlayTargetObjectHit();
                    break;
                }

                if (destroyed) continue;
                if (StageSprite.Overlaps(player, target.Sprite, 0.8f))
                {
                    Return(targetPool, targets, targetIndex);
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                Vector2 targetPosition = target.Sprite.Position;
                bool escaped = verticalControl ? targetPosition.x > bounds.xMax + 30f : targetPosition.y < bounds.yMin - 30f;
                if (escaped)
                {
                    Return(targetPool, targets, targetIndex);
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Context.ApplyDamage(Random.Range(9, 12));
                    if (!IsRunning)
                    {
                        return;
                    }
                }
            }

            RemoveOutside(shotPool, shots, bounds, 80f);
            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerSprite();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            shotTimer = BeamFireInterval;
            targetTimer = 2f * SpawnIntervalScale;
        }

        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void Spawn(StageSpritePool pool, List<MovingObject> list, Vector2 position, Vector2 velocity, float rotationZ,
            Sprite telegraphSprite = null, float telegraphSeconds = 0f)
        {
            if (pool == null) return;
            StageSprite sprite = pool.Rent();
            bool telegraph = telegraphSprite != null && telegraphSeconds > 0f;
            Vector2 telegraphPosition = position;
            if (telegraph)
            {
                Rect bounds = host.BoundsPx;
                if (velocity.x > 0f) telegraphPosition.x = bounds.xMin + 24f;
                else if (velocity.x < 0f) telegraphPosition.x = bounds.xMax - 24f;
                else if (velocity.y > 0f) telegraphPosition.y = bounds.yMin + 24f;
                else if (velocity.y < 0f) telegraphPosition.y = bounds.yMax - 24f;
            }

            Sprite activeSprite = sprite.Art;
            Vector2 activeSize = sprite.SizePx;
            sprite.Position = telegraph ? telegraphPosition : position;
            sprite.RotationZ = rotationZ;
            if (telegraph)
            {
                sprite.SetArt(telegraphSprite, Color.white);
                sprite.SizePx = new Vector2(42f, 42f);
            }

            list.Add(new MovingObject
            {
                Sprite = sprite,
                Velocity = velocity,
                ActiveSprite = activeSprite,
                ActiveSize = activeSize,
                ActiveStartPosition = position,
                ActiveRotationZ = rotationZ,
                TelegraphRemaining = telegraphSeconds
            });
        }

        private static void MoveAll(List<MovingObject> list, float deltaTime)
        {
            foreach (MovingObject item in list)
            {
                if (item.TelegraphRemaining > 0f)
                {
                    item.TelegraphRemaining = Mathf.Max(0f, item.TelegraphRemaining - deltaTime);
                    float phase = Mathf.PingPong(item.TelegraphRemaining * 8f, 1f);
                    item.Sprite.Color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    if (item.TelegraphRemaining <= 0f)
                    {
                        item.Sprite.Position = item.ActiveStartPosition;
                        item.Sprite.RotationZ = item.ActiveRotationZ;
                        item.Sprite.SetArt(item.ActiveSprite, new Color(1f, 0.31f, 0.64f));
                        item.Sprite.SizePx = item.ActiveSize;
                    }

                    continue;
                }

                item.Sprite.Position += item.Velocity * deltaTime;
            }
        }

        private static void RemoveOutside(StageSpritePool pool, List<MovingObject> list, Rect bounds, float margin)
        {
            for (int index = list.Count - 1; index >= 0; index--)
            {
                Vector2 position = list[index].Sprite.Position;
                if (position.x > bounds.xMax + margin || position.x < bounds.xMin - margin ||
                    position.y > bounds.yMax + margin || position.y < bounds.yMin - margin) Return(pool, list, index);
            }
        }

        private static void Return(StageSpritePool pool, List<MovingObject> list, int index)
        {
            if (list == null || (uint)index >= (uint)list.Count)
            {
                return;
            }

            MovingObject item = list[index];
            list.RemoveAt(index);
            pool.Return(item.Sprite);
        }

        private void ReturnAll()
        {
            for (int index = shots.Count - 1; index >= 0; index--) Return(shotPool, shots, index);
            for (int index = targets.Count - 1; index >= 0; index--) Return(targetPool, targets, index);
        }

        private void ResetView()
        {
            ReturnAll();
            movement.Reset();
            destroyedTargets = 0;
            damageFlash = 0f;
            RefreshPlayerHome();
            RefreshPlayerSprite();
        }

        private void RefreshPlayerHome()
        {
            if (stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            Vector2 size = stage.Player.SizePx;
            stage.Player.Position = verticalControl
                ? new Vector2(bounds.xMax - size.x * PlayerEdgeInset - EdgeSafetyPadding, 0f)
                : new Vector2(0f, bounds.yMin + size.y * PlayerEdgeInset + EdgeSafetyPadding);
            ApplyPlayerOrientation();
        }

        private void ApplyPlayerOrientation()
        {
            if (stage == null)
            {
                return;
            }

            stage.Player.Scale = Vector2.one;
            stage.Player.RotationZ = verticalControl ? PlayerVerticalZDegrees : 0f;
        }

        private void RefreshPlayerSprite()
        {
            if (stage == null)
            {
                return;
            }

            Sprite sprite = damageFlash > 0f && stage.PlayerHitSprite != null ? stage.PlayerHitSprite : normalPlayerSprite;
            stage.Player.SetArt(sprite, PlayerFallback);
        }
    }
}
