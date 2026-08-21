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
        private sealed class FallingItem
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Image Graphic;
            public float Speed;
            public float MissFeedbackRemaining;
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
        }

        private void Update()
        {
            if (!IsRunning) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || playArea == null || catcher == null) return;
            Rect bounds = playArea.rect;
            Vector2 position = catcher.anchoredPosition;
            float lower = verticalControl ? bounds.yMin + catcher.rect.height * 0.5f : bounds.xMin + catcher.rect.width * 0.5f;
            float upper = verticalControl ? bounds.yMax - catcher.rect.height * 0.5f : bounds.xMax - catcher.rect.width * 0.5f;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper);
            if (verticalControl)
            {
                position.x = bounds.xMin + catcher.rect.width * 0.6f;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + catcher.rect.height * 0.6f;
            }
            catcher.anchoredPosition = position;

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnItem();
                spawnTimer = 3f;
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
                if (UiCollision.Overlaps(catcher, item.Rect, 0.84f))
                {
                    caught++;
                    audioService?.PlayTargetObjectHit();
                    ReturnItem(index);
                    continue;
                }
                bool missed = verticalControl
                    ? item.Rect.anchoredPosition.x > bounds.xMax + 45f
                    : item.Rect.anchoredPosition.y < bounds.yMin - 45f;
                if (missed)
                {
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayTargetObjectPlayerHit();
                    if (missSprite != null && item.Graphic != null)
                    {
                        item.Graphic.sprite = missSprite;
                        item.Graphic.color = Color.white;
                        item.Graphic.preserveAspect = true;
                        item.MissFeedbackRemaining = 0.32f;
                    }
                    else
                    {
                        ReturnItem(index);
                    }
                }
            }
            RefreshStatus();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.4f;
        }
        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void SpawnItem()
        {
            if (itemTemplate == null || Context.Pool == null) return;
            GameObject instance = Context.Pool.Rent(itemTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
            rect.anchoredPosition = verticalControl
                ? new Vector2(playArea.rect.xMin - 40f, Random.Range(playArea.rect.yMin + 40f, playArea.rect.yMax - 40f))
                : new Vector2(Random.Range(playArea.rect.xMin + 40f, playArea.rect.xMax - 40f), playArea.rect.yMax + 40f);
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
            items.Add(new FallingItem { Instance = instance, Rect = rect, Graphic = image, Speed = 105f });
            audioService?.PlayTargetObjectSpawn();
        }

        private void ReturnItem(int index)
        {
            GameObject instance = items[index].Instance;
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
            if (catcher != null) catcher.anchoredPosition = Vector2.zero;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (status != null) status.text = $"받기 {caught}";
        }
    }
}
