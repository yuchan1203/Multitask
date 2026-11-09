using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Grid dodge: step around a 5x5 board while arrows slide across its rows and columns. The scene is a world stage
    /// (<see cref="GridDodgeStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class GridDodgeMinigameModule : MinigameModuleBase
    {
        /// <summary>Grid cell centers from grid-background.svg viewBox width 280.</summary>
        private static readonly float[] CellCenterFractions = { 28f / 280f, 84f / 280f, 140f / 280f, 196f / 280f, 252f / 280f };
        private const float HazardSpeed = 60f;
        // Hazard SVG points up; Unity Z is CCW. These face the travel direction.
        private const float ArrowUpZDegrees = 0f;
        private const float ArrowDownZDegrees = 180f;
        private const float ArrowRightZDegrees = 270f;
        private const float ArrowLeftZDegrees = 90f;

        private sealed class HazardState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
        }

        private readonly List<HazardState> hazards = new();
        private readonly GridMovementModel grid = new();
        private WorldStageHost host;
        private GridDodgeStageLayout stage;
        private StageSpritePool pool;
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
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, GridDodgeStageLayout layout, Key left, Key right, Key down, Key up, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            RefreshPlayerPosition();
        }

        /// <summary>Where a cell's centre is on the stage, for bots and tests.</summary>
        public float CellCenterPx(int cell) => CellAxis(cell);

        public void CopyHazards(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (HazardState hazard in hazards)
            {
                into.Add(new StageObjectSnapshot(hazard.Sprite.Position, hazard.Velocity));
            }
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
            if (!IsRunning || stage == null || host == null)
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

            Rect bounds = host.BoundsPx;
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                hazard.Sprite.Position += hazard.Velocity * deltaTime;
                if (StageSprite.Overlaps(stage.Player, hazard.Sprite, 0.78f))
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

                Vector2 position = hazard.Sprite.Position;
                if (position.x < bounds.xMin - 70f || position.x > bounds.xMax + 70f ||
                    position.y < bounds.yMin - 70f || position.y > bounds.yMax + 70f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerColor();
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
            if (stage == null || pool == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            int side = Random.Range(0, 4);
            int cell = Random.Range(GridMovementModel.MinimumCell, GridMovementModel.MaximumCell + 1);
            float speed = HazardSpeed * ObjectSpeedScale;
            Vector2 position;
            Vector2 velocity;
            float rotationZ;
            if (side < 2)
            {
                position = new Vector2(side == 0 ? bounds.xMin - 40f : bounds.xMax + 40f, CellAxis(cell));
                velocity = new Vector2(side == 0 ? speed : -speed, 0f);
                rotationZ = side == 0 ? ArrowRightZDegrees : ArrowLeftZDegrees;
            }
            else
            {
                position = new Vector2(CellAxis(cell), side == 2 ? bounds.yMin - 40f : bounds.yMax + 40f);
                velocity = new Vector2(0f, side == 2 ? speed : -speed);
                rotationZ = side == 2 ? ArrowUpZDegrees : ArrowDownZDegrees;
            }

            StageSprite sprite = pool.Rent();
            sprite.Position = position;
            sprite.RotationZ = rotationZ;
            sprite.SetArt(stage.SpawnTemplate.Art, new Color(1f, 0.28f, 0.6f));
            hazards.Add(new HazardState { Sprite = sprite, Velocity = velocity });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float CellAxis(int cell)
        {
            int clamped = Mathf.Clamp(cell - GridMovementModel.MinimumCell, 0, CellCenterFractions.Length - 1);
            return (CellCenterFractions[clamped] - 0.5f) * stage.Board.SizePx.x;
        }

        private void RefreshPlayerPosition()
        {
            if (stage != null)
            {
                stage.Player.Position = new Vector2(CellAxis(grid.Cell.x), CellAxis(grid.Cell.y));
            }
        }

        private void RefreshPlayerColor()
        {
            if (stage != null)
            {
                stage.Player.Color = damageFlash > 0f
                    ? new Color(1f, 0.28f, 0.36f)
                    : stage.Player.HasArt ? Color.white : new Color(0.65f, 1f, 0.35f);
            }
        }

        private void ReturnHazard(int index)
        {
            if ((uint)index >= (uint)hazards.Count)
            {
                return;
            }

            HazardState hazard = hazards[index];
            hazards.RemoveAt(index);
            pool.Return(hazard.Sprite);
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
            RefreshPlayerColor();
        }
    }
}
