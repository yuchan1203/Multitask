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
        private sealed class ObstaclePair
        {
            public GameObject LowerInstance;
            public RectTransform LowerRect;
            public GameObject UpperInstance;
            public RectTransform UpperRect;
            public float Speed;
        }

        private readonly List<ObstaclePair> obstacles = new();
        private readonly FlightMotionModel motion = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject obstacleTemplate;
        private GameAudioService audioService;
        private Key flapKey = Key.Space;
        private float spawnTimer;
        private float boundaryDamageCooldown;
        private float damageFlash;

        public float PlayerHeight => motion.Position;
        public int ActiveObstaclePairCount => obstacles.Count;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key actionKey, GameAudioService audio)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            obstacleTemplate = obstaclePrefab;
            flapKey = actionKey;
            audioService = audio;
            RefreshPlayerPosition();
        }

        private void Update()
        {
            if (IsRunning)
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
            bool hitBoundary;
            motion.Step(deltaTime, flap, bounds.yMin + verticalMargin, bounds.yMax - verticalMargin, out hitBoundary);
            RefreshPlayerPosition();
            if (flap)
            {
                audioService?.PlayMove();
            }

            boundaryDamageCooldown = Mathf.Max(0f, boundaryDamageCooldown - deltaTime);
            if (hitBoundary && boundaryDamageCooldown <= 0f)
            {
                ApplyHit(4, 7);
                boundaryDamageCooldown = 0.7f;
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstaclePair();
                spawnTimer = Random.Range(1.55f, 2.05f);
            }

            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ObstaclePair pair = obstacles[index];
                Vector2 movement = Vector2.left * (pair.Speed * deltaTime);
                pair.LowerRect.anchoredPosition += movement;
                pair.UpperRect.anchoredPosition += movement;
                if (UiCollision.Overlaps(player, pair.LowerRect, 0.78f) || UiCollision.Overlaps(player, pair.UpperRect, 0.78f))
                {
                    ApplyHit(5, 8);
                    ReturnObstaclePair(index);
                    continue;
                }

                if (pair.LowerRect.anchoredPosition.x < bounds.xMin - 100f)
                {
                    ReturnObstaclePair(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.color = damageFlash > 0f ? new Color(1f, 0.28f, 0.36f) : Color.white;
            }
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.8f;
        }

        protected override void OnGameStopped()
        {
            ReturnAllObstacles();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnObstaclePair()
        {
            if (obstacleTemplate == null || Context.Pool == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            float gapSize = Mathf.Clamp(bounds.height * 0.42f, 125f, 180f);
            float gapCenter = Random.Range(bounds.yMin + gapSize * 0.7f, bounds.yMax - gapSize * 0.7f);
            float lowerHeight = Mathf.Max(30f, gapCenter - gapSize * 0.5f - bounds.yMin);
            float upperHeight = Mathf.Max(30f, bounds.yMax - (gapCenter + gapSize * 0.5f));
            float spawnX = bounds.xMax + 45f;

            GameObject lower = Context.Pool.Rent(obstacleTemplate, playArea);
            RectTransform lowerRect = lower.GetComponent<RectTransform>();
            lowerRect.sizeDelta = new Vector2(48f, lowerHeight);
            lowerRect.localScale = Vector3.one;
            lowerRect.anchoredPosition = new Vector2(spawnX, bounds.yMin + lowerHeight * 0.5f);

            GameObject upper = Context.Pool.Rent(obstacleTemplate, playArea);
            RectTransform upperRect = upper.GetComponent<RectTransform>();
            upperRect.sizeDelta = new Vector2(48f, upperHeight);
            upperRect.localScale = new Vector3(1f, -1f, 1f);
            upperRect.anchoredPosition = new Vector2(spawnX, bounds.yMax - upperHeight * 0.5f);

            obstacles.Add(new ObstaclePair
            {
                LowerInstance = lower,
                LowerRect = lowerRect,
                UpperInstance = upper,
                UpperRect = upperRect,
                Speed = Random.Range(215f, 285f)
            });
            audioService?.PlaySpawn();
        }

        private void ApplyHit(int minimumInclusive, int maximumExclusive)
        {
            Context.ApplyDamage(Random.Range(minimumInclusive, maximumExclusive));
            audioService?.PlayHit();
            damageFlash = 0.2f;
        }

        private void RefreshPlayerPosition()
        {
            if (playArea != null && player != null)
            {
                player.anchoredPosition = new Vector2(playArea.rect.xMin + Mathf.Max(72f, player.rect.width), motion.Position);
                player.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(motion.Velocity * 0.045f, -18f, 18f));
            }
        }

        private void ReturnObstaclePair(int index)
        {
            ObstaclePair pair = obstacles[index];
            obstacles.RemoveAt(index);
            pair.LowerRect.sizeDelta = new Vector2(48f, 170f);
            pair.UpperRect.sizeDelta = new Vector2(48f, 170f);
            pair.LowerRect.localScale = Vector3.one;
            pair.UpperRect.localScale = Vector3.one;
            Context.Pool.Return(pair.LowerInstance);
            Context.Pool.Return(pair.UpperInstance);
        }

        private void ReturnAllObstacles()
        {
            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ReturnObstaclePair(index);
            }
        }

        private void ResetView()
        {
            ReturnAllObstacles();
            motion.Reset();
            boundaryDamageCooldown = 0f;
            damageFlash = 0f;
            RefreshPlayerPosition();
        }
    }
}
