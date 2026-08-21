using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    public sealed class DodgeMinigameModule : MinigameModuleBase
    {
        private sealed class HazardState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
            public Image Graphic;
            public float TelegraphRemaining;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
        }

        private readonly List<HazardState> hazards = new();
        private readonly DodgeMovementModel movement = new();

        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject hazardTemplate;
        private GameAudioService audioService;
        private Sprite projectileSprite;
        private Sprite heavyProjectileSprite;
        private Sprite warningSprite;
        private bool verticalMovement;
        private float spawnTimer;
        private float damageFlash;
        private Key negativeKey = Key.LeftArrow;
        private Key positiveKey = Key.RightArrow;

        public Vector2 PlayerPosition => player == null ? Vector2.zero : player.anchoredPosition;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalMovement;

        public void ConfigureView(
            RectTransform area,
            RectTransform playerRect,
            Image playerGraphic,
            GameObject hazardPrefab,
            bool movesVertically,
            GameAudioService audio,
            Sprite projectile,
            Sprite heavyProjectile,
            Key moveNegative = Key.LeftArrow,
            Key movePositive = Key.RightArrow,
            Sprite telegraphSprite = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = playerGraphic;
            hazardTemplate = hazardPrefab;
            verticalMovement = movesVertically;
            audioService = audio;
            projectileSprite = projectile;
            heavyProjectileSprite = heavyProjectile;
            warningSprite = telegraphSprite;
            negativeKey = moveNegative;
            positiveKey = movePositive;
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            float axis = (Context.Input.IsKeyHeld(positiveKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(negativeKey) ? 1f : 0f);
            TickGame(Time.deltaTime, verticalMovement ? new Vector2(0f, axis) : new Vector2(axis, 0f));
        }

        public void TickGame(float deltaTime, Vector2 input)
        {
            if (!IsRunning || playArea == null || player == null)
            {
                return;
            }

            MovePlayer(deltaTime, input);
            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard();
                spawnTimer = Random.Range(1f, 2f);
            }

            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                if (hazard.TelegraphRemaining > 0f)
                {
                    hazard.TelegraphRemaining = Mathf.Max(0f, hazard.TelegraphRemaining - deltaTime);
                    if (hazard.Graphic != null)
                    {
                        float phase = Mathf.PingPong(hazard.TelegraphRemaining * 8f, 1f);
                        hazard.Graphic.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    }
                    if (hazard.TelegraphRemaining <= 0f)
                    {
                        ActivateHazard(hazard);
                    }
                    continue;
                }
                hazard.Rect.anchoredPosition += hazard.Velocity * deltaTime;
                if (IsOverlapping(player, hazard.Rect, 0.82f))
                {
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.18f;
                    ReturnHazard(index);
                    continue;
                }

                Vector2 position = hazard.Rect.anchoredPosition;
                Rect bounds = playArea.rect;
                if (position.x < bounds.xMin - 100f || position.x > bounds.xMax + 100f ||
                    position.y < bounds.yMin - 100f || position.y > bounds.yMax + 100f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.color = damageFlash > 0f
                    ? new Color(1f, 0.3f, 0.4f)
                    : playerImage.sprite != null ? Color.white : new Color(0.35f, 0.9f, 1f);
            }
        }

        public void SpawnHazardForTest(Vector2 anchoredPosition, Vector2 velocity)
        {
            SpawnHazardAt(anchoredPosition, velocity, false);
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 1f;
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
            Rect bounds = playArea.rect;
            Vector2 size = player.rect.size;
            Vector2 position = player.anchoredPosition;
            if (verticalMovement)
            {
                position.y = movement.Step(position.y, input.y, deltaTime, bounds.yMin + size.y * 0.5f, bounds.yMax - size.y * 0.5f);
            }
            else
            {
                position.x = movement.Step(position.x, input.x, deltaTime, bounds.xMin + size.x * 0.5f, bounds.xMax - size.x * 0.5f);
            }
            player.anchoredPosition = position;
        }

        private void SpawnHazard()
        {
            Rect bounds = playArea.rect;
            bool heavy = Random.Range(0, 3) == 0;
            if (verticalMovement)
            {
                SpawnHazardAt(
                    new Vector2(bounds.xMin - 35f, Random.Range(bounds.yMin + 35f, bounds.yMax - 35f)),
                    new Vector2(90f, 0f),
                    heavy,
                    50f / 30f);
            }
            else
            {
                SpawnHazardAt(
                    new Vector2(Random.Range(bounds.xMin + 35f, bounds.xMax - 35f), bounds.yMax + 35f),
                    new Vector2(0f, -90f),
                    heavy,
                    50f / 30f);
            }
        }

        private void SpawnHazardAt(Vector2 anchoredPosition, Vector2 velocity, bool heavy, float telegraphSeconds = 0f)
        {
            if (hazardTemplate == null || Context.Pool == null)
            {
                return;
            }

            GameObject instance = Context.Pool.Rent(hazardTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            Vector2 warningPosition = anchoredPosition;
            if (telegraphSeconds > 0f && warningSprite != null)
            {
                Rect bounds = playArea.rect;
                if (velocity.x > 0f) warningPosition.x = bounds.xMin + 24f;
                else if (velocity.x < 0f) warningPosition.x = bounds.xMax - 24f;
                else if (velocity.y > 0f) warningPosition.y = bounds.yMin + 24f;
                else if (velocity.y < 0f) warningPosition.y = bounds.yMax - 24f;
            }
            rect.anchoredPosition = warningPosition;
            rect.localScale = heavy ? Vector3.one * 1.25f : Vector3.one;
            Image graphic = instance.GetComponent<Image>();
            if (graphic != null)
            {
                Sprite activeSprite = heavy ? heavyProjectileSprite : projectileSprite;
                graphic.sprite = telegraphSeconds > 0f && warningSprite != null ? warningSprite : activeSprite;
                graphic.preserveAspect = graphic.sprite != null;
                graphic.color = graphic.sprite != null ? Color.white : heavy ? new Color(1f, 0.7f, 0.25f) : new Color(1f, 0.28f, 0.6f);
            }

            Vector2 activeSize = heavy ? new Vector2(42f, 42f) : new Vector2(30f, 42f);
            rect.sizeDelta = telegraphSeconds > 0f && warningSprite != null ? new Vector2(38f, 38f) : activeSize;

            hazards.Add(new HazardState
            {
                Instance = instance,
                Rect = rect,
                Velocity = velocity,
                Graphic = graphic,
                TelegraphRemaining = telegraphSeconds,
                ActiveSprite = heavy ? heavyProjectileSprite : projectileSprite,
                ActiveSize = activeSize,
                ActiveStartPosition = anchoredPosition
            });
            audioService?.PlayAvoidObjectSpawn();
        }

        private void ReturnHazard(int index)
        {
            HazardState hazard = hazards[index];
            hazards.RemoveAt(index);
            Context.Pool.Return(hazard.Instance);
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
            if (player != null)
            {
                player.anchoredPosition = Vector2.zero;
            }
            if (playerImage != null)
            {
                playerImage.color = playerImage.sprite != null ? Color.white : new Color(0.35f, 0.9f, 1f);
            }
        }

        private static void ActivateHazard(HazardState hazard)
        {
            hazard.Rect.anchoredPosition = hazard.ActiveStartPosition;
            hazard.Rect.sizeDelta = hazard.ActiveSize;
            if (hazard.Graphic == null)
            {
                return;
            }
            hazard.Graphic.sprite = hazard.ActiveSprite;
            hazard.Graphic.preserveAspect = hazard.ActiveSprite != null;
            hazard.Graphic.color = hazard.ActiveSprite != null ? Color.white : new Color(1f, 0.28f, 0.6f);
        }

        private static bool IsOverlapping(RectTransform first, RectTransform second, float forgiveness)
        {
            Vector2 delta = first.anchoredPosition - second.anchoredPosition;
            Vector2 threshold = (first.rect.size + second.rect.size) * 0.5f * forgiveness;
            return Mathf.Abs(delta.x) < threshold.x && Mathf.Abs(delta.y) < threshold.y;
        }
    }
}
