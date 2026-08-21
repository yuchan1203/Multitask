using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class JumpMinigameModule : MinigameModuleBase
    {
        private sealed class ObstacleState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public float Speed;
        }

        private readonly List<ObstacleState> obstacles = new();
        private readonly JumpMotionModel motion = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject obstacleTemplate;
        private GameAudioService audioService;
        private Key jumpKey = Key.RightShift;
        private Sprite normalPlayerSprite;
        private Sprite hitPlayerSprite;
        private float spawnTimer;
        private float damageFlash;

        public float JumpHeight => motion.Height;
        public bool IsGrounded => motion.IsGrounded;
        public int ActiveObstacleCount => obstacles.Count;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key actionKey, GameAudioService audio, Sprite damagedPlayerSprite = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            obstacleTemplate = obstaclePrefab;
            jumpKey = actionKey;
            audioService = audio;
            normalPlayerSprite = playerImage?.sprite;
            hitPlayerSprite = damagedPlayerSprite;
            RefreshPlayerPosition();
        }

        private void Update()
        {
            if (IsRunning)
            {
                TickGame(Time.deltaTime, Context.Input.WasKeyPressedThisFrame(jumpKey));
            }
        }

        public void TickGame(float deltaTime, bool jumpPressed)
        {
            if (!IsRunning || playArea == null || player == null)
            {
                return;
            }

            bool wasGrounded = motion.IsGrounded;
            motion.Step(deltaTime, jumpPressed);
            if (jumpPressed && wasGrounded)
            {
                audioService?.PlayPlayerAction();
            }
            RefreshPlayerPosition();

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstacle();
                spawnTimer = Random.Range(4f, 6f);
            }

            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ObstacleState obstacle = obstacles[index];
                obstacle.Rect.anchoredPosition += Vector2.left * (obstacle.Speed * deltaTime);
                if (UiCollision.Overlaps(player, obstacle.Rect, 0.78f))
                {
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.2f;
                    ReturnObstacle(index);
                    continue;
                }

                if (obstacle.Rect.anchoredPosition.x < playArea.rect.xMin - 80f)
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
            spawnTimer = 4f;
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

            GameObject instance = Context.Pool.Rent(obstacleTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one * Random.Range(0.85f, 1.2f);
            rect.anchoredPosition = new Vector2(playArea.rect.xMax + 50f, GroundY(rect));
            obstacles.Add(new ObstacleState { Instance = instance, Rect = rect, Speed = 120f });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float GroundY(RectTransform rect)
        {
            return playArea.rect.yMin + rect.rect.height * Mathf.Abs(rect.localScale.y) * 0.5f + 12f;
        }

        private void RefreshPlayerPosition()
        {
            if (playArea != null && player != null)
            {
                float baseY = playArea.rect.yMin + player.rect.height * 0.5f + 12f;
                player.anchoredPosition = new Vector2(playArea.rect.xMin + Mathf.Max(86f, player.rect.width), baseY + motion.Height);
                player.localRotation = Quaternion.Euler(0f, 0f, motion.IsGrounded ? 0f : -8f);
            }
        }

        private void ReturnObstacle(int index)
        {
            GameObject instance = obstacles[index].Instance;
            obstacles.RemoveAt(index);
            Context.Pool.Return(instance);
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
    }
}
