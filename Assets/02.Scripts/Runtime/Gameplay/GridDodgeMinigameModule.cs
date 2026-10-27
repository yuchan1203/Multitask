using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class GridDodgeMinigameModule : MinigameModuleBase
    {
        /// <summary>Grid cell centers from grid-background.svg viewBox width 280.</summary>
        private static readonly float[] CellCenterFractions = { 28f / 280f, 84f / 280f, 140f / 280f, 196f / 280f, 252f / 280f };
        private const float DefaultGridSpan = 224f;
        private const float HazardSpeed = 60f;
        // Hazard SVG points up; Unity Z is CCW. These face the travel direction.
        private const float ArrowUpZDegrees = 0f;
        private const float ArrowDownZDegrees = 180f;
        private const float ArrowRightZDegrees = 270f;
        private const float ArrowLeftZDegrees = 90f;
        private sealed class HazardState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
        }

        private readonly List<HazardState> hazards = new();
        private readonly GridMovementModel grid = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private Image backgroundImage;
        private GameObject hazardTemplate;
        private GameAudioService audioService;
        private Key leftKey = Key.LeftArrow;
        private Key rightKey = Key.RightArrow;
        private Key downKey = Key.DownArrow;
        private Key upKey = Key.UpArrow;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;

        public Vector2Int CurrentCell => grid.Cell;
        public int ActiveHazardCount => hazards.Count;

        public void ConfigureView(RectTransform area, RectTransform playerRect, Image graphic, GameObject obstaclePrefab,
            Key left, Key right, Key down, Key up, GameAudioService audio, Image backgroundGraphic = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            backgroundImage = backgroundGraphic;
            hazardTemplate = obstaclePrefab;
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
            RefreshPlayerPosition();
        }

        private void Update()
        {
            if (!HasGameplayInput)
            {
                return;
            }

            Vector2Int direction = Vector2Int.zero;
            if (Context.Input.WasKeyPressedThisFrame(leftKey)) direction.x = -1;
            else if (Context.Input.WasKeyPressedThisFrame(rightKey)) direction.x = 1;
            if (Context.Input.WasKeyPressedThisFrame(downKey)) direction.y = -1;
            else if (Context.Input.WasKeyPressedThisFrame(upKey)) direction.y = 1;
            TickGame(Time.deltaTime, direction);
        }

        public void TickGame(float deltaTime, Vector2Int direction)
        {
            if (!IsRunning || playArea == null || player == null)
            {
                return;
            }

            inputCooldown = Mathf.Max(0f, inputCooldown - deltaTime);
            if (direction != Vector2Int.zero && inputCooldown <= 0f && grid.Move(direction))
            {
                inputCooldown = 0.2f;
                RefreshPlayerPosition();
                audioService?.PlayPlayerMove();
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard();
                spawnTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
            }

            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                hazard.Rect.anchoredPosition += hazard.Velocity * deltaTime;
                if (UiCollision.Overlaps(player, hazard.Rect, 0.78f))
                {
                    ReturnHazard(index);
                    audioService?.PlayAvoidObjectHit();
                    damageFlash = 0.18f;
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                Vector2 position = hazard.Rect.anchoredPosition;
                Rect bounds = playArea.rect;
                if (position.x < bounds.xMin - 70f || position.x > bounds.xMax + 70f ||
                    position.y < bounds.yMin - 70f || position.y > bounds.yMax + 70f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            if (playerImage != null)
            {
                playerImage.color = damageFlash > 0f
                    ? new Color(1f, 0.28f, 0.36f)
                    : playerImage.sprite != null ? Color.white : new Color(0.65f, 1f, 0.35f);
            }
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 2f * SpawnIntervalScale;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnHazard()
        {
            if (hazardTemplate == null || Context.Pool == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            int side = Random.Range(0, 4);
            int cell = Random.Range(GridMovementModel.MinimumCell, GridMovementModel.MaximumCell + 1);
            float speed = HazardSpeed * ObjectSpeedScale;
            Vector2 position;
            Vector2 velocity;
            float rotationZ;
            if (side < 2)
            {
                position = new Vector2(side == 0 ? bounds.xMin - 40f : bounds.xMax + 40f, CellY(cell));
                velocity = new Vector2(side == 0 ? speed : -speed, 0f);
                rotationZ = side == 0 ? ArrowRightZDegrees : ArrowLeftZDegrees;
            }
            else
            {
                position = new Vector2(CellX(cell), side == 2 ? bounds.yMin - 40f : bounds.yMax + 40f);
                velocity = new Vector2(0f, side == 2 ? speed : -speed);
                rotationZ = side == 2 ? ArrowUpZDegrees : ArrowDownZDegrees;
            }

            GameObject instance = Context.Pool.Rent(hazardTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = position;
            rect.localEulerAngles = new Vector3(0f, 0f, rotationZ);
            Image hazardGraphic = instance.GetComponent<Image>();
            if (hazardGraphic != null)
            {
                hazardGraphic.preserveAspect = hazardGraphic.sprite != null;
                hazardGraphic.color = hazardGraphic.sprite != null ? Color.white : hazardGraphic.color;
            }

            hazards.Add(new HazardState { Instance = instance, Rect = rect, Velocity = velocity });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float CellX(int cell)
        {
            return CellAxis(cell);
        }

        private float CellY(int cell)
        {
            return CellAxis(cell);
        }

        private float CellAxis(int cell)
        {
            int clamped = Mathf.Clamp(cell - GridMovementModel.MinimumCell, 0, CellCenterFractions.Length - 1);
            float fraction = CellCenterFractions[clamped];
            return (fraction - 0.5f) * GridSpan();
        }

        private float GridSpan()
        {
            if (backgroundImage != null)
            {
                return backgroundImage.rectTransform.rect.width;
            }

            return DefaultGridSpan;
        }

        private void RefreshPlayerPosition()
        {
            if (playArea != null && player != null)
            {
                player.anchoredPosition = new Vector2(CellX(grid.Cell.x), CellY(grid.Cell.y));
            }
        }

        private void ReturnHazard(int index)
        {
            if ((uint)index >= (uint)hazards.Count)
            {
                return;
            }

            HazardState hazard = hazards[index];
            if (hazard.Rect != null)
            {
                hazard.Rect.localEulerAngles = Vector3.zero;
            }

            GameObject instance = hazard.Instance;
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
            grid.Reset();
            damageFlash = 0f;
            inputCooldown = 0f;
            RefreshPlayerPosition();
            if (playerImage != null)
            {
                playerImage.color = playerImage.sprite != null ? Color.white : new Color(0.65f, 1f, 0.35f);
            }
        }
    }
}
