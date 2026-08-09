using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class DodgeMinigameModule : MinigameModuleBase
    {
        private sealed class HazardState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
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
        private bool verticalMovement;
        private float spawnTimer;
        private float damageFlash;

        public Vector2 PlayerPosition => player == null ? Vector2.zero : player.anchoredPosition;
        public int ActiveHazardCount => hazards.Count;

        public void ConfigureView(
            RectTransform area,
            RectTransform playerRect,
            Image playerGraphic,
            GameObject hazardPrefab,
            bool movesVertically,
            GameAudioService audio,
            Sprite projectile,
            Sprite heavyProjectile)
        {
            playArea = area;
            player = playerRect;
            playerImage = playerGraphic;
            hazardTemplate = hazardPrefab;
            verticalMovement = movesVertically;
            audioService = audio;
            projectileSprite = projectile;
            heavyProjectileSprite = heavyProjectile;
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            TickGame(Time.deltaTime, Context.Input.ReadVector2("Move"));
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
                hazard.Rect.anchoredPosition += hazard.Velocity * deltaTime;
                if (IsOverlapping(player, hazard.Rect, 0.82f))
                {
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayHit();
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
                playerImage.color = damageFlash > 0f ? new Color(1f, 0.3f, 0.4f) : new Color(0.35f, 0.9f, 1f);
            }
        }

        public void SpawnHazardForTest(Vector2 anchoredPosition, Vector2 velocity)
        {
            SpawnHazardAt(anchoredPosition, velocity, false);
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.35f;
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
            bool heavy = Random.Range(1, 4) != 1;
            if (verticalMovement)
            {
                SpawnHazardAt(
                    new Vector2(bounds.xMin - 35f, Random.Range(bounds.yMin + 35f, bounds.yMax - 35f)),
                    new Vector2(heavy ? 255f : 330f, 0f),
                    heavy);
            }
            else
            {
                SpawnHazardAt(
                    new Vector2(Random.Range(bounds.xMin + 35f, bounds.xMax - 35f), bounds.yMax + 35f),
                    new Vector2(0f, heavy ? -255f : -330f),
                    heavy);
            }
        }

        private void SpawnHazardAt(Vector2 anchoredPosition, Vector2 velocity, bool heavy)
        {
            if (hazardTemplate == null || Context.Pool == null)
            {
                return;
            }

            GameObject instance = Context.Pool.Rent(hazardTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPosition;
            rect.localScale = heavy ? Vector3.one * 1.25f : Vector3.one;
            Image graphic = instance.GetComponent<Image>();
            if (graphic != null)
            {
                graphic.sprite = heavy ? heavyProjectileSprite : projectileSprite;
                graphic.preserveAspect = graphic.sprite != null;
                graphic.color = heavy ? new Color(1f, 0.7f, 0.25f) : new Color(1f, 0.28f, 0.6f);
            }

            hazards.Add(new HazardState { Instance = instance, Rect = rect, Velocity = velocity });
            audioService?.PlayProjectile(heavy);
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
        }

        private static bool IsOverlapping(RectTransform first, RectTransform second, float forgiveness)
        {
            Vector2 delta = first.anchoredPosition - second.anchoredPosition;
            Vector2 threshold = (first.rect.size + second.rect.size) * 0.5f * forgiveness;
            return Mathf.Abs(delta.x) < threshold.x && Mathf.Abs(delta.y) < threshold.y;
        }
    }
}
