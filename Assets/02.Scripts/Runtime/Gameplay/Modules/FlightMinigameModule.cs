using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class FlightMinigameModule : MinigameModuleBase
    {
        private sealed class Obstacle
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Image Graphic;
            public Sprite ActiveSprite;
            public float Speed;
            public float TelegraphRemaining;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
        }

        private readonly List<Obstacle> obstacles = new();
        private readonly FlightMotionModel motion = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject obstacleTemplate;
        private GameAudioService audioService;
        private Key flapKey = Key.Numpad0;
        private Sprite normalPlayerSprite;
        private Sprite hitPlayerSprite;
        private Sprite warningSprite;
        private float spawnTimer;
        private float damageFlash;

        public float PlayerHeight => motion.Position;
        public int ActiveObstacleCount => obstacles.Count;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key actionKey, GameAudioService audio, Sprite damagedPlayerSprite = null, Sprite obstacleWarningSprite = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            obstacleTemplate = obstaclePrefab;
            flapKey = actionKey;
            audioService = audio;
            normalPlayerSprite = playerImage?.sprite;
            hitPlayerSprite = damagedPlayerSprite;
            warningSprite = obstacleWarningSprite;
            RefreshPlayerPosition();
        }

        private void Update()
        {
            if (HasGameplayInput)
            {
                TickGame(Time.deltaTime, Context.Input.WasKeyPressedThisFrame(flapKey));
            }
        }

        public void TickGame(float deltaTime, bool flap)
        {
            if (!IsRunning || playArea == null || player == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            float verticalMargin = player.rect.height * 0.5f;
            motion.Step(deltaTime, flap, bounds.yMin + verticalMargin, bounds.yMax - verticalMargin, out _);
            RefreshPlayerPosition();
            if (flap)
            {
                audioService?.PlayPlayerAction();
            }

            // The source clamps to floor/ceiling; only an obstacle collision costs health.

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstacle();
                spawnTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
            }

            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                Obstacle obstacle = obstacles[index];
                if (obstacle.TelegraphRemaining > 0f)
                {
                    obstacle.TelegraphRemaining = Mathf.Max(0f, obstacle.TelegraphRemaining - deltaTime);
                    if (obstacle.Graphic != null)
                    {
                        float phase = Mathf.PingPong(obstacle.TelegraphRemaining * 8f, 1f);
                        obstacle.Graphic.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    }
                    if (obstacle.TelegraphRemaining <= 0f)
                    {
                        ActivateObstacle(obstacle);
                    }
                    continue;
                }
                obstacle.Rect.anchoredPosition += Vector2.left * (obstacle.Speed * deltaTime);
                if (UiCollision.Overlaps(player, obstacle.Rect, 0.78f))
                {
                    ReturnObstacle(index);
                    ApplyHit(4, 7);
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                if (obstacle.Rect.anchoredPosition.x < bounds.xMin - 100f)
                {
                    ReturnObstacle(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.sprite = damageFlash > 0f && hitPlayerSprite != null ? hitPlayerSprite : normalPlayerSprite;
                playerImage.color = playerImage.sprite != null ? Color.white : damageFlash > 0f ? new Color(1f, 0.28f, 0.36f) : Color.white;
                playerImage.preserveAspect = playerImage.sprite != null;
            }
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 2f * SpawnIntervalScale;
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
            if (obstacleTemplate == null || Context.Pool == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            float obstacleHeight = Mathf.Clamp(bounds.height * 0.58f, 130f, 180f);
            float halfHeight = obstacleHeight * 0.5f;
            float spawnY = Random.Range(bounds.yMin + halfHeight, bounds.yMax - halfHeight);
            float spawnX = bounds.xMax + 45f;

            GameObject instance = Context.Pool.Rent(obstacleTemplate, playArea);
            RectTransform obstacleRect = instance.GetComponent<RectTransform>();
            Vector2 activeSize = new(48f, obstacleHeight);
            obstacleRect.sizeDelta = warningSprite != null ? new Vector2(42f, 42f) : activeSize;
            obstacleRect.localScale = Vector3.one;
            Vector2 activePosition = new(spawnX, spawnY);
            obstacleRect.anchoredPosition = warningSprite != null
                ? new Vector2(bounds.xMax - 24f, spawnY)
                : activePosition;
            Image graphic = instance.GetComponent<Image>();
            Sprite activeSprite = graphic?.sprite;
            if (graphic != null)
            {
                if (warningSprite != null)
                {
                    graphic.sprite = warningSprite;
                }
                graphic.color = graphic.sprite != null ? Color.white : graphic.color;
                graphic.preserveAspect = graphic.sprite != null;
            }

            obstacles.Add(new Obstacle
            {
                Instance = instance,
                Rect = obstacleRect,
                Graphic = graphic,
                ActiveSprite = activeSprite,
                Speed = 120f * ObjectSpeedScale,
                TelegraphRemaining = warningSprite != null ? 0.72f : 0f,
                ActiveSize = activeSize,
                ActiveStartPosition = activePosition
            });
            audioService?.PlayAvoidObjectSpawn();
        }

        private void ApplyHit(int minimumInclusive, int maximumExclusive)
        {
            Context.ApplyDamage(Random.Range(minimumInclusive, maximumExclusive));
            audioService?.PlayAvoidObjectHit();
            damageFlash = 0.2f;
        }

        private void RefreshPlayerPosition()
        {
            if (playArea != null && player != null)
            {
                player.anchoredPosition = new Vector2(playArea.rect.xMin + Mathf.Max(player.rect.width * 0.5f + 4f, 16f), motion.Position);
                player.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(motion.Velocity * 0.045f, -18f, 18f));
            }
        }

        private void ReturnObstacle(int index)
        {
            if ((uint)index >= (uint)obstacles.Count)
            {
                return;
            }

            Obstacle obstacle = obstacles[index];
            obstacles.RemoveAt(index);
            obstacle.Rect.sizeDelta = new Vector2(48f, 170f);
            obstacle.Rect.localScale = Vector3.one;
            if (obstacle.Graphic != null)
            {
                obstacle.Graphic.sprite = obstacle.ActiveSprite;
                obstacle.Graphic.color = Color.white;
                obstacle.Graphic.preserveAspect = obstacle.ActiveSprite != null;
            }
            Context.Pool.Return(obstacle.Instance);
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
            if (playerImage != null)
            {
                playerImage.sprite = normalPlayerSprite;
                playerImage.color = Color.white;
                playerImage.preserveAspect = normalPlayerSprite != null;
            }
        }

        private static void ActivateObstacle(Obstacle obstacle)
        {
            obstacle.Rect.anchoredPosition = obstacle.ActiveStartPosition;
            obstacle.Rect.sizeDelta = obstacle.ActiveSize;
            if (obstacle.Graphic == null)
            {
                return;
            }
            obstacle.Graphic.sprite = obstacle.ActiveSprite;
            obstacle.Graphic.color = Color.white;
            obstacle.Graphic.preserveAspect = obstacle.ActiveSprite != null;
        }
    }
}
