using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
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
        private const float MeteorTelegraphLead = 69f;
        /// <summary>Beam/player costume points up; +90° Z aims left, -90° aims right.</summary>
        private const float BeamUpZDegrees = 0f;
        private const float BeamLeftZDegrees = 90f;
        private const float BeamRightZDegrees = -90f;
        /// <summary>WS meteors travel left→right; sprite faces travel at +90° Z (180° from -90°).</summary>
        private const float MeteorVerticalZDegrees = BeamLeftZDegrees;
        private const float PlayerVerticalZDegrees = 90f;

        private sealed class MovingObject
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
            public Image Graphic;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public float TelegraphRemaining;
        }

        private readonly List<MovingObject> shots = new();
        private readonly List<MovingObject> targets = new();
        private readonly DodgeMovementModel movement = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject shotTemplate;
        private GameObject targetTemplate;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private bool verticalControl;
        private Sprite normalPlayerSprite;
        private Sprite hitPlayerSprite;
        private Sprite warningSprite;
        private float shotTimer;
        private float targetTimer;
        private float damageFlash;
        private int destroyedTargets;

        public int DestroyedTargets => destroyedTargets;
        public int ActiveShotCount => shots.Count;
        public int ActiveTargetCount => targets.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public Vector2 PlayerPosition => player == null ? Vector2.zero : player.anchoredPosition;

        public void ConfigureView(RectTransform area, RectTransform playerRect, GameObject projectilePrefab,
            GameObject enemyPrefab, TMP_Text statusText, Key negative, Key positive, bool vertical, GameAudioService audio,
            Image playerGraphic = null, Sprite damagedPlayerSprite = null, Sprite targetWarningSprite = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = playerGraphic;
            shotTemplate = projectilePrefab;
            targetTemplate = enemyPrefab;
            status = statusText;
            leftKey = negative;
            rightKey = positive;
            verticalControl = vertical;
            audioService = audio;
            normalPlayerSprite = playerImage?.sprite;
            hitPlayerSprite = damagedPlayerSprite;
            warningSprite = targetWarningSprite;
            ApplyPlayerOrientation();
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || playArea == null || player == null) return;
            Rect bounds = playArea.rect;
            Vector2 position = player.anchoredPosition;
            float lower = verticalControl
                ? bounds.yMin + player.rect.height * PlayerMoveHalfExtent + EdgeSafetyPadding
                : bounds.xMin + player.rect.width * PlayerMoveHalfExtent + EdgeSafetyPadding;
            float upper = verticalControl
                ? bounds.yMax - player.rect.height * PlayerMoveHalfExtent - EdgeSafetyPadding
                : bounds.xMax - player.rect.width * PlayerMoveHalfExtent - EdgeSafetyPadding;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper, PlayerInputGain);
            if (verticalControl)
            {
                position.x = bounds.xMax - player.rect.width * PlayerEdgeInset - EdgeSafetyPadding;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + player.rect.height * PlayerEdgeInset + EdgeSafetyPadding;
            }
            player.anchoredPosition = position;
            ApplyPlayerOrientation();

            shotTimer -= deltaTime;
            targetTimer -= deltaTime;
            if (shotTimer <= 0f)
            {
                Vector2 direction = verticalControl ? Vector2.left : Vector2.up;
                float beamRotation = verticalControl ? BeamLeftZDegrees : BeamUpZDegrees;
                Spawn(shotTemplate, shots, player.anchoredPosition + direction * BeamSpawnOffset, direction * BeamSpeed, beamRotation);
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
                Spawn(targetTemplate, targets, spawn, velocity, meteorRotation, warningSprite, MeteorTelegraphSeconds);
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
                    if (!UiCollision.Overlaps(target.Rect, shots[shotIndex].Rect, 0.75f)) continue;
                    Return(shots, shotIndex);
                    Return(targets, targetIndex);
                    destroyedTargets++;
                    destroyed = true;
                    audioService?.PlayTargetObjectHit();
                    break;
                }
                if (destroyed) continue;
                if (UiCollision.Overlaps(player, target.Rect, 0.8f))
                {
                    Return(targets, targetIndex);
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }
                bool escaped = verticalControl
                    ? target.Rect.anchoredPosition.x > bounds.xMax + 30f
                    : target.Rect.anchoredPosition.y < bounds.yMin - 30f;
                if (escaped)
                {
                    Return(targets, targetIndex);
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Context.ApplyDamage(Random.Range(9, 12));
                    if (!IsRunning)
                    {
                        return;
                    }
                }
            }
            RemoveOutside(shots, bounds, 80f);
            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerSprite();
            RefreshStatus();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            shotTimer = BeamFireInterval;
            targetTimer = 2f * SpawnIntervalScale;
        }

        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void Spawn(GameObject template, List<MovingObject> list, Vector2 position, Vector2 velocity, float rotationZ,
            Sprite telegraphSprite = null, float telegraphSeconds = 0f)
        {
            if (template == null || Context.Pool == null) return;
            GameObject instance = Context.Pool.Rent(template, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            Vector2 telegraphPosition = position;
            if (telegraphSprite != null && telegraphSeconds > 0f)
            {
                Rect bounds = playArea.rect;
                if (velocity.x > 0f) telegraphPosition.x = bounds.xMin + 24f;
                else if (velocity.x < 0f) telegraphPosition.x = bounds.xMax - 24f;
                else if (velocity.y > 0f) telegraphPosition.y = bounds.yMin + 24f;
                else if (velocity.y < 0f) telegraphPosition.y = bounds.yMax - 24f;
            }

            rect.anchoredPosition = telegraphSprite != null && telegraphSeconds > 0f ? telegraphPosition : position;
            rect.localEulerAngles = new Vector3(0f, 0f, rotationZ);
            Image graphic = instance.GetComponent<Image>();
            Sprite activeSprite = graphic?.sprite;
            Vector2 activeSize = rect.sizeDelta;
            if (graphic != null)
            {
                if (telegraphSprite != null && telegraphSeconds > 0f)
                {
                    graphic.sprite = telegraphSprite;
                    rect.sizeDelta = new Vector2(42f, 42f);
                }
                graphic.color = graphic.sprite != null ? Color.white : graphic.color;
                graphic.preserveAspect = graphic.sprite != null;
            }
            list.Add(new MovingObject
            {
                Instance = instance,
                Rect = rect,
                Velocity = velocity,
                Graphic = graphic,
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
                    if (item.Graphic != null)
                    {
                        float phase = Mathf.PingPong(item.TelegraphRemaining * 8f, 1f);
                        item.Graphic.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    }
                    if (item.TelegraphRemaining <= 0f && item.Graphic != null)
                    {
                        item.Rect.anchoredPosition = item.ActiveStartPosition;
                        item.Rect.localEulerAngles = new Vector3(0f, 0f, item.ActiveRotationZ);
                        item.Graphic.sprite = item.ActiveSprite;
                        item.Graphic.color = Color.white;
                        item.Graphic.preserveAspect = item.ActiveSprite != null;
                        item.Rect.sizeDelta = item.ActiveSize;
                    }
                    continue;
                }
                item.Rect.anchoredPosition += item.Velocity * deltaTime;
            }
        }

        private void RemoveOutside(List<MovingObject> list, Rect bounds, float margin)
        {
            for (int index = list.Count - 1; index >= 0; index--)
            {
                Vector2 position = list[index].Rect.anchoredPosition;
                if (position.x > bounds.xMax + margin || position.x < bounds.xMin - margin ||
                    position.y > bounds.yMax + margin || position.y < bounds.yMin - margin) Return(list, index);
            }
        }

        private void Return(List<MovingObject> list, int index)
        {
            if (list == null || (uint)index >= (uint)list.Count)
            {
                return;
            }

            MovingObject item = list[index];
            GameObject instance = item.Instance;
            item.Rect.sizeDelta = item.ActiveSize;
            item.Rect.localEulerAngles = Vector3.zero;
            if (item.Graphic != null)
            {
                item.Graphic.sprite = item.ActiveSprite;
                item.Graphic.color = Color.white;
                item.Graphic.preserveAspect = item.ActiveSprite != null;
            }
            list.RemoveAt(index);
            Context.Pool.Return(instance);
        }

        private void ReturnAll()
        {
            for (int index = shots.Count - 1; index >= 0; index--) Return(shots, index);
            for (int index = targets.Count - 1; index >= 0; index--) Return(targets, index);
        }

        private void ResetView()
        {
            ReturnAll();
            movement.Reset();
            destroyedTargets = 0;
            damageFlash = 0f;
            RefreshPlayerHome();
            RefreshPlayerSprite();
            RefreshStatus();
        }

        private void RefreshPlayerHome()
        {
            if (player == null || playArea == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            player.anchoredPosition = verticalControl
                ? new Vector2(bounds.xMax - player.rect.width * PlayerEdgeInset - EdgeSafetyPadding, 0f)
                : new Vector2(0f, bounds.yMin + player.rect.height * PlayerEdgeInset + EdgeSafetyPadding);
            ApplyPlayerOrientation();
        }

        private void ApplyPlayerOrientation()
        {
            if (player == null)
            {
                return;
            }

            player.localScale = Vector3.one;
            player.localRotation = verticalControl
                ? Quaternion.Euler(0f, 0f, PlayerVerticalZDegrees)
                : Quaternion.identity;
        }

        private void RefreshPlayerSprite()
        {
            if (playerImage == null)
            {
                return;
            }
            playerImage.sprite = damageFlash > 0f && hitPlayerSprite != null ? hitPlayerSprite : normalPlayerSprite;
            playerImage.color = playerImage.sprite != null ? Color.white : FallbackColor();
            playerImage.preserveAspect = playerImage.sprite != null;
        }

        private static Color FallbackColor() => new(0.35f, 0.9f, 1f);

        private void RefreshStatus()
        {
            if (status != null) status.text = $"격추 {destroyedTargets}";
        }
    }
}
