using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class CatchMinigameModule : MinigameModuleBase
    {
        private const float SpawnInterval = 3f;
        private const float ItemSpeed = 157.5f;
        private const float CatcherInputMultiplier = 2f;
        private const float MissHoldSeconds = 0.85f;
        /// <summary>Bowl costume opens upward; +90° Z opens left for side-catch variants.</summary>
        private const float SideFacingZDegrees = 90f;

        private sealed class FallingItem
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Image Graphic;
            public float Speed;
            public float MissFeedbackRemaining;
            public bool MissResolved;
        }

        private readonly List<FallingItem> items = new();
        private readonly DodgeMovementModel movement = new();
        private RectTransform playArea;
        private RectTransform catcher;
        private GameObject itemTemplate;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private bool verticalControl;
        private Sprite[] itemSprites = System.Array.Empty<Sprite>();
        private Sprite missSprite;
        private float spawnTimer;
        private int caught;

        public int CaughtCount => caught;
        public bool UsesVerticalPlayAxis => verticalControl;
        public int ActiveItemCount => items.Count;
        public Vector2 CatcherPosition => catcher != null ? catcher.anchoredPosition : Vector2.zero;

        public bool TryGetFirstItemPosition(out Vector2 position)
        {
            if (items.Count == 0 || items[0].Rect == null)
            {
                position = default;
                return false;
            }

            position = items[0].Rect.anchoredPosition;
            return true;
        }

        public void ConfigureView(RectTransform area, RectTransform catcherRect, GameObject fallingItemPrefab,
            TMP_Text statusText, Key negative, Key positive, bool vertical, GameAudioService audio,
            Sprite[] collectibleSprites = null, Sprite missedSprite = null)
        {
            playArea = area;
            catcher = catcherRect;
            itemTemplate = fallingItemPrefab;
            status = statusText;
            leftKey = negative;
            rightKey = positive;
            verticalControl = vertical;
            audioService = audio;
            itemSprites = collectibleSprites == null ? System.Array.Empty<Sprite>() : (Sprite[])collectibleSprites.Clone();
            missSprite = missedSprite;
            ApplyOrientation();
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || playArea == null || catcher == null) return;
            Rect bounds = playArea.rect;
            UpdateCatcher(deltaTime, horizontalInput, bounds);

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnItem();
                spawnTimer = SpawnInterval * SpawnIntervalScale;
            }

            for (int index = items.Count - 1; index >= 0; index--)
            {
                FallingItem item = items[index];
                if (item.MissFeedbackRemaining > 0f)
                {
                    item.MissFeedbackRemaining -= deltaTime;
                    if (item.MissFeedbackRemaining <= 0f)
                    {
                        ReturnItem(index);
                    }
                    continue;
                }

                item.Rect.anchoredPosition += (verticalControl ? Vector2.right : Vector2.down) * (item.Speed * deltaTime);

                if (!item.MissResolved && UiCollision.Overlaps(catcher, item.Rect, 0.84f))
                {
                    caught++;
                    audioService?.PlayCatchReward();
                    ReturnItem(index);
                    continue;
                }

                if (!item.MissResolved && HasHitFloor(item.Rect, bounds))
                {
                    ResolveMiss(item, bounds);
                }
            }

            RefreshStatus();
        }

        private void UpdateCatcher(float deltaTime, float horizontalInput, Rect bounds)
        {
            Vector2 position = catcher.anchoredPosition;
            float moveHalf = MoveAxisHalfExtent();
            float lower = verticalControl ? bounds.yMin + moveHalf : bounds.xMin + moveHalf;
            float upper = verticalControl ? bounds.yMax - moveHalf : bounds.xMax - moveHalf;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper, CatcherInputMultiplier);
            if (verticalControl)
            {
                // Basket sits on the right edge; food travels left → right into the open bowl.
                position.x = bounds.xMax - DepthHalfExtent();
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + DepthHalfExtent();
            }

            catcher.anchoredPosition = position;
        }

        private void ResolveMiss(FallingItem item, Rect bounds)
        {
            item.MissResolved = true;
            Context.ApplyDamage(Random.Range(4, 7));
            audioService?.PlayTargetObjectPlayerHit();
            if (!IsRunning)
            {
                return;
            }

            Vector2 pos = item.Rect.anchoredPosition;
            if (verticalControl)
            {
                pos.x = bounds.xMax - item.Rect.rect.width * 0.5f;
            }
            else
            {
                pos.y = bounds.yMin + item.Rect.rect.height * 0.5f;
            }

            item.Rect.anchoredPosition = pos;

            if (missSprite != null && item.Graphic != null)
            {
                item.Graphic.sprite = missSprite;
                item.Graphic.color = Color.white;
                item.Graphic.preserveAspect = true;
                item.MissFeedbackRemaining = MissHoldSeconds;
            }
            else
            {
                item.MissFeedbackRemaining = 0.05f;
            }
        }

        private bool HasHitFloor(RectTransform itemRect, Rect bounds)
        {
            if (verticalControl)
            {
                return itemRect.anchoredPosition.x >= bounds.xMax - itemRect.rect.width * 0.45f;
            }

            return itemRect.anchoredPosition.y <= bounds.yMin + itemRect.rect.height * 0.45f;
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.4f * SpawnIntervalScale;
        }

        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void SpawnItem()
        {
            if (itemTemplate == null || Context.Pool == null) return;
            GameObject instance = Context.Pool.Rent(itemTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
            rect.localEulerAngles = new Vector3(0f, 0f, verticalControl ? SideFacingZDegrees : 0f);
            // Spawn just outside the masked play area so food enters through the curtain.
            rect.anchoredPosition = verticalControl
                ? new Vector2(playArea.rect.xMin - 48f, Random.Range(playArea.rect.yMin + 24f, playArea.rect.yMax - 24f))
                : new Vector2(Random.Range(playArea.rect.xMin + 24f, playArea.rect.xMax - 24f), playArea.rect.yMax + 48f);
            Image image = instance.GetComponent<Image>();
            if (image != null)
            {
                if (itemSprites.Length > 0)
                {
                    image.sprite = itemSprites[Random.Range(0, itemSprites.Length)];
                }
                image.preserveAspect = image.sprite != null;
                image.color = image.sprite != null ? Color.white : new Color(0.65f, 1f, 0.35f);
            }

            items.Add(new FallingItem
            {
                Instance = instance,
                Rect = rect,
                Graphic = image,
                Speed = ItemSpeed * ObjectSpeedScale,
                MissFeedbackRemaining = 0f,
                MissResolved = false
            });
            audioService?.PlayTargetObjectSpawn();
        }

        private void ReturnItem(int index)
        {
            FallingItem item = items[index];
            if (item.Rect != null)
            {
                item.Rect.localEulerAngles = Vector3.zero;
                item.Rect.localScale = Vector3.one;
            }

            GameObject instance = item.Instance;
            items.RemoveAt(index);
            Context.Pool.Return(instance);
        }

        private void ReturnAll()
        {
            for (int index = items.Count - 1; index >= 0; index--) ReturnItem(index);
        }

        private void ResetView()
        {
            ReturnAll();
            movement.Reset();
            caught = 0;
            ApplyOrientation();
            if (catcher != null && playArea != null)
            {
                Rect bounds = playArea.rect;
                catcher.anchoredPosition = verticalControl
                    ? new Vector2(bounds.xMax - DepthHalfExtent(), 0f)
                    : new Vector2(0f, bounds.yMin + DepthHalfExtent());
            }

            RefreshStatus();
        }

        private void ApplyOrientation()
        {
            if (catcher == null) return;
            catcher.localEulerAngles = new Vector3(0f, 0f, verticalControl ? SideFacingZDegrees : 0f);
        }

        private float MoveAxisHalfExtent()
        {
            // After +90° Z, local width becomes the vertical silhouette for side catch.
            return verticalControl
                ? Mathf.Max(catcher.rect.width, catcher.rect.height) * 0.5f
                : catcher.rect.width * 0.5f;
        }

        private float DepthHalfExtent()
        {
            return verticalControl
                ? Mathf.Min(catcher.rect.width, catcher.rect.height) * 0.5f + 4f
                : catcher.rect.height * 0.5f + 4f;
        }

        private void RefreshStatus()
        {
            if (status != null) status.text = $"받기 {caught}";
        }
    }
}
