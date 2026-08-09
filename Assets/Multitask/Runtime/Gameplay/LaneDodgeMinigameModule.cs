using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class LaneDodgeMinigameModule : MinigameModuleBase
    {
        private sealed class HazardState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public float Speed;
        }

        private readonly List<HazardState> hazards = new();
        private readonly LaneGridModel lane = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private GameObject hazardTemplate;
        private GameAudioService audioService;
        private Key leftKey = Key.A;
        private Key rightKey = Key.D;
        private float spawnTimer;
        private float damageFlash;

        public int CurrentLane => lane.CurrentLane;
        public int ActiveHazardCount => hazards.Count;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key moveLeft, Key moveRight, GameAudioService audio)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            hazardTemplate = obstaclePrefab;
            leftKey = moveLeft;
            rightKey = moveRight;
            audioService = audio;
            RefreshPlayerPosition();
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            int direction = Context.Input.WasKeyPressedThisFrame(leftKey) ? -1 :
                Context.Input.WasKeyPressedThisFrame(rightKey) ? 1 : 0;
            TickGame(Time.deltaTime, direction);
        }

        public void TickGame(float deltaTime, int direction)
        {
            if (!IsRunning || playArea == null || player == null)
            {
                return;
            }

            if (direction != 0 && lane.Move(direction))
            {
                RefreshPlayerPosition();
                audioService?.PlayMove();
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard(Random.Range(0, LaneGridModel.LaneCount));
                spawnTimer = Random.Range(0.85f, 1.45f);
            }

            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                hazard.Rect.anchoredPosition += Vector2.down * (hazard.Speed * deltaTime);
                if (UiCollision.Overlaps(player, hazard.Rect))
                {
                    Context.ApplyDamage(Random.Range(5, 8));
                    audioService?.PlayHit();
                    damageFlash = 0.18f;
                    ReturnHazard(index);
                    continue;
                }

                if (hazard.Rect.anchoredPosition.y < playArea.rect.yMin - 70f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.color = damageFlash > 0f ? new Color(1f, 0.28f, 0.36f) : new Color(0.35f, 0.9f, 1f);
            }
        }

        public void SpawnHazardForTest(int laneIndex)
        {
            SpawnHazard(Mathf.Clamp(laneIndex, 0, LaneGridModel.LaneCount - 1));
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.45f;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnHazard(int laneIndex)
        {
            if (hazardTemplate == null || Context.Pool == null)
            {
                return;
            }

            GameObject instance = Context.Pool.Rent(hazardTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(LaneX(laneIndex), playArea.rect.yMax + 45f);
            hazards.Add(new HazardState { Instance = instance, Rect = rect, Speed = Random.Range(245f, 335f) });
            audioService?.PlaySpawn();
        }

        private float LaneX(int laneIndex)
        {
            Rect bounds = playArea.rect;
            float margin = Mathf.Max(32f, player.rect.width * 0.6f);
            return Mathf.Lerp(bounds.xMin + margin, bounds.xMax - margin, laneIndex / (float)(LaneGridModel.LaneCount - 1));
        }

        private void RefreshPlayerPosition()
        {
            if (playArea == null || player == null)
            {
                return;
            }

            player.anchoredPosition = new Vector2(LaneX(lane.CurrentLane), playArea.rect.yMin + player.rect.height * 0.75f);
        }

        private void ReturnHazard(int index)
        {
            GameObject instance = hazards[index].Instance;
            hazards.RemoveAt(index);
            Context.Pool.Return(instance);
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
            lane.Reset();
            damageFlash = 0f;
            RefreshPlayerPosition();
        }
    }
}
