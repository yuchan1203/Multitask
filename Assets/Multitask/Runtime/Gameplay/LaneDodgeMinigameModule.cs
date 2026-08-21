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
        private Image boardImage;
        private GameObject hazardTemplate;
        private GameAudioService audioService;
        private Key leftKey = Key.A;
        private Key rightKey = Key.D;
        private bool verticalControl;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;
        private Sprite[] boardSprites = System.Array.Empty<Sprite>();
        private Sprite[] hitBoardSprites = System.Array.Empty<Sprite>();

        public int CurrentLane => lane.CurrentLane;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public float BoardZRotation => boardImage == null ? 0f : boardImage.rectTransform.localEulerAngles.z;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key moveNegative, Key movePositive, bool vertical, GameAudioService audio,
            Image boardGraphic = null, Sprite[] normalBoards = null, Sprite[] damagedBoards = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            boardImage = boardGraphic;
            hazardTemplate = obstaclePrefab;
            leftKey = moveNegative;
            rightKey = movePositive;
            verticalControl = vertical;
            audioService = audio;
            boardSprites = normalBoards == null ? System.Array.Empty<Sprite>() : (Sprite[])normalBoards.Clone();
            hitBoardSprites = damagedBoards == null ? System.Array.Empty<Sprite>() : (Sprite[])damagedBoards.Clone();
            if (boardImage != null)
            {
                boardImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, verticalControl ? 90f : 0f);
            }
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

            inputCooldown = Mathf.Max(0f, inputCooldown - deltaTime);
            if (direction != 0 && inputCooldown <= 0f && lane.Move(direction))
            {
                inputCooldown = 0.2f;
                RefreshPlayerPosition();
                audioService?.PlayPlayerMove();
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard(Random.Range(0, LaneGridModel.LaneCount));
                spawnTimer = Random.Range(2f, 4f);
            }

            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                hazard.Rect.anchoredPosition += (verticalControl ? Vector2.right : Vector2.down) * (hazard.Speed * deltaTime);
                if (UiCollision.Overlaps(player, hazard.Rect))
                {
                    Context.ApplyDamage(Random.Range(4, 7));
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.18f;
                    ReturnHazard(index);
                    continue;
                }

                bool outside = verticalControl
                    ? hazard.Rect.anchoredPosition.x > playArea.rect.xMax + 70f
                    : hazard.Rect.anchoredPosition.y < playArea.rect.yMin - 70f;
                if (outside)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.color = boardSprites.Length > 0
                    ? Color.clear
                    : damageFlash > 0f ? new Color(1f, 0.28f, 0.36f) : new Color(0.35f, 0.9f, 1f);
            }
            RefreshBoardSprite();
        }

        public void SpawnHazardForTest(int laneIndex)
        {
            SpawnHazard(Mathf.Clamp(laneIndex, 0, LaneGridModel.LaneCount - 1));
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 2f;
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
            rect.anchoredPosition = verticalControl
                ? new Vector2(playArea.rect.xMin - 45f, LaneY(laneIndex))
                : new Vector2(LaneX(laneIndex), playArea.rect.yMax + 45f);
            hazards.Add(new HazardState { Instance = instance, Rect = rect, Speed = 60f });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float LaneX(int laneIndex)
        {
            Rect bounds = playArea.rect;
            float margin = Mathf.Max(32f, player.rect.width * 0.6f);
            return Mathf.Lerp(bounds.xMin + margin, bounds.xMax - margin, laneIndex / (float)(LaneGridModel.LaneCount - 1));
        }

        private float LaneY(int laneIndex)
        {
            Rect bounds = playArea.rect;
            float margin = Mathf.Max(32f, player.rect.height * 0.6f);
            return Mathf.Lerp(bounds.yMin + margin, bounds.yMax - margin, laneIndex / (float)(LaneGridModel.LaneCount - 1));
        }

        private void RefreshPlayerPosition()
        {
            if (playArea == null || player == null)
            {
                return;
            }

            player.anchoredPosition = verticalControl
                ? new Vector2(playArea.rect.xMin + player.rect.width * 0.75f, LaneY(lane.CurrentLane))
                : new Vector2(LaneX(lane.CurrentLane), playArea.rect.yMin + player.rect.height * 0.75f);
            RefreshBoardSprite();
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
            inputCooldown = 0f;
            RefreshPlayerPosition();
        }

        private void RefreshBoardSprite()
        {
            if (boardImage == null)
            {
                return;
            }

            Sprite[] source = damageFlash > 0f && hitBoardSprites.Length == LaneGridModel.LaneCount
                ? hitBoardSprites
                : boardSprites;
            if (source.Length != LaneGridModel.LaneCount)
            {
                return;
            }

            boardImage.sprite = source[Mathf.Clamp(lane.CurrentLane, 0, source.Length - 1)];
            boardImage.color = Color.white;
            boardImage.preserveAspect = boardImage.sprite != null;
        }
    }
}
