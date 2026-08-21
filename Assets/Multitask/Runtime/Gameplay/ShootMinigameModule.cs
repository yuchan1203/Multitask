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
        private sealed class MovingObject
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
            public Image Graphic;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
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
        }

        private void Update()
        {
            if (!IsRunning) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || playArea == null || player == null) return;
            Rect bounds = playArea.rect;
            Vector2 position = player.anchoredPosition;
            float lower = verticalControl ? bounds.yMin + player.rect.height * 0.5f : bounds.xMin + player.rect.width * 0.5f;
            float upper = verticalControl ? bounds.yMax - player.rect.height * 0.5f : bounds.xMax - player.rect.width * 0.5f;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper);
            if (verticalControl)
            {
                position.x = bounds.xMin + player.rect.width * 0.65f;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + player.rect.height * 0.65f;
            }
            player.anchoredPosition = position;

            shotTimer -= deltaTime;
            targetTimer -= deltaTime;
            if (shotTimer <= 0f)
            {
                Vector2 direction = verticalControl ? Vector2.right : Vector2.up;
                Spawn(shotTemplate, shots, player.anchoredPosition + direction * 36f, direction * 360f);
                shotTimer = 0.1f;
                audioService?.PlayPlayerAction();
            }
            if (targetTimer <= 0f)
            {
                Vector2 spawn = verticalControl
                    ? new Vector2(bounds.xMax + 45f, Random.Range(bounds.yMin + 45f, bounds.yMax - 45f))
                    : new Vector2(Random.Range(bounds.xMin + 45f, bounds.xMax - 45f), bounds.yMax + 45f);
                Vector2 velocity = verticalControl ? Vector2.left * 60f : Vector2.down * 60f;
                Spawn(targetTemplate, targets, spawn, velocity, warningSprite, 0.72f);
                targetTimer = Random.Range(2f, 4f);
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
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Return(targets, targetIndex);
                    continue;
                }
                bool escaped = verticalControl
                    ? target.Rect.anchoredPosition.x < bounds.xMin - 30f
                    : target.Rect.anchoredPosition.y < bounds.yMin - 30f;
                if (escaped)
                {
                    Context.ApplyDamage(Random.Range(9, 12));
                    audioService?.PlayTargetObjectPlayerHit();
                    damageFlash = 0.22f;
                    Return(targets, targetIndex);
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
            shotTimer = 0.1f;
            targetTimer = 2f;
        }

        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void Spawn(GameObject template, List<MovingObject> list, Vector2 position, Vector2 velocity,
            Sprite telegraphSprite = null, float telegraphSeconds = 0f)
        {
            if (template == null || Context.Pool == null) return;
            GameObject instance = Context.Pool.Rent(template, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = telegraphSprite != null && telegraphSeconds > 0f
                ? position + velocity.normalized * 69f
                : position;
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
            MovingObject item = list[index];
            GameObject instance = item.Instance;
            item.Rect.sizeDelta = item.ActiveSize;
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
            if (player != null) player.anchoredPosition = Vector2.zero;
            RefreshPlayerSprite();
            RefreshStatus();
        }

        private void RefreshPlayerSprite()
        {
            if (playerImage == null)
            {
                return;
            }
            playerImage.sprite = damageFlash > 0f && hitPlayerSprite != null ? hitPlayerSprite : normalPlayerSprite;
            playerImage.color = playerImage.sprite != null ? Color.white : M3FallbackColor();
            playerImage.preserveAspect = playerImage.sprite != null;
        }

        private static Color M3FallbackColor() => new(0.35f, 0.9f, 1f);

        private void RefreshStatus()
        {
            if (status != null) status.text = $"격추 {destroyedTargets}";
        }
    }
}
