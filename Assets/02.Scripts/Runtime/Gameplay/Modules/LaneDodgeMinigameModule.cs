using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Lane dodge: hop between five lanes while arrows cross the board. The scene is a world stage
    /// (<see cref="LaneDodgeStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class LaneDodgeMinigameModule : MinigameModuleBase
    {
        private const float SpawnIntervalMin = 1f;
        private const float SpawnIntervalMax = 2f;
        private const float HazardSpeed = 120f;
        private const float TelegraphSeconds = 50f / 30f;
        /// <summary>Lane hazard costume points up; +90° CCW offset aligns imported sprite with travel axis.</summary>
        private const float ArrowUpZDegrees = 90f;
        private const float ArrowDownZDegrees = 270f;
        private const float ArrowRightZDegrees = 0f;
        private const float ArrowLeftZDegrees = 180f;
        private const float WarningRotationZDegrees = 0f;
        /// <summary>Lane center positions from lane-background.svg viewBox width 479.</summary>
        private static readonly float[] LaneCenterFractions = { 54.3f / 479f, 146.9f / 479f, 239.5f / 479f, 332.1f / 479f, 420.7f / 479f };
        private const float VerticalLaneSpan = 380f;
        private static readonly Vector2 HazardSize = new(34f, 46f);
        private static readonly Vector2 WarningSize = new(38f, 38f);

        private sealed class HazardState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float TelegraphRemaining;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public Sprite ActiveSprite;
        }

        private readonly List<HazardState> hazards = new();
        private readonly LaneGridModel lane = new();
        private WorldStageHost host;
        private LaneDodgeStageLayout stage;
        private StageSpritePool pool;
        private GameAudioService audioService;
        private Key leftKey = Key.A;
        private Key rightKey = Key.D;
        private bool verticalControl;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;
        private Sprite playerSprite;
        private float horizontalLaneSpan = 500f;

        public int CurrentLane => lane.CurrentLane;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public float PlayerZRotation => stage == null ? 0f : stage.Player.RotationZ;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, LaneDodgeStageLayout layout, Key moveNegative, Key movePositive, bool vertical,
            GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            leftKey = moveNegative;
            rightKey = movePositive;
            verticalControl = vertical;
            audioService = audio;
            playerSprite = stage.Player.Art;
            horizontalLaneSpan = stage.Board.SizePx.x;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyShape();
            RefreshPlayerVisual();
            RefreshPlayerPosition();
        }

        /// <summary>Where the lane's centre is across the play area (x for the AD variant, y for the WS one), for bots and tests.</summary>
        public float LaneCenterPx(int laneIndex) => LaneAxisPosition(laneIndex);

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

            int direction = Context.Input.WasKeyPressedThisFrame(leftKey) ? -1 :
                Context.Input.WasKeyPressedThisFrame(rightKey) ? 1 : 0;
            TickGame(Time.deltaTime, direction);
        }

        public void TickGame(float deltaTime, int direction)
        {
            if (!IsRunning || stage == null || host == null)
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
                SpawnHazard(Random.Range(0, LaneGridModel.LaneCount), Random.value < 0.5f);
                spawnTimer = Random.Range(SpawnIntervalMin, SpawnIntervalMax) * SpawnIntervalScale;
            }

            Rect bounds = host.BoundsPx;
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                if (hazard.TelegraphRemaining > 0f)
                {
                    hazard.TelegraphRemaining = Mathf.Max(0f, hazard.TelegraphRemaining - deltaTime);
                    float phase = Mathf.PingPong(hazard.TelegraphRemaining * 8f, 1f);
                    hazard.Sprite.Color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    if (hazard.TelegraphRemaining <= 0f)
                    {
                        ActivateHazard(hazard);
                    }

                    continue;
                }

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
            RefreshPlayerVisual();
        }

        public void SpawnHazardForTest(int laneIndex, bool fromNegativeEdge = true)
        {
            if (Context == null)
            {
                throw new System.InvalidOperationException("Lane dodge module must be initialized before spawning test hazards.");
            }

            SpawnHazard(Mathf.Clamp(laneIndex, 0, LaneGridModel.LaneCount - 1), fromNegativeEdge);
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = SpawnIntervalMin * SpawnIntervalScale;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnHazard(int laneIndex, bool fromNegativeEdge)
        {
            if (stage == null || pool == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            Vector2 startPosition;
            Vector2 velocity;
            Vector2 warningPosition;
            float rotationZ;
            if (verticalControl)
            {
                float laneY = LaneAxisPosition(laneIndex);
                if (fromNegativeEdge)
                {
                    startPosition = new Vector2(bounds.xMin - 45f, laneY);
                    velocity = new Vector2(HazardSpeed, 0f);
                    warningPosition = new Vector2(bounds.xMin + 24f, laneY);
                    rotationZ = ArrowRightZDegrees;
                }
                else
                {
                    startPosition = new Vector2(bounds.xMax + 45f, laneY);
                    velocity = new Vector2(-HazardSpeed, 0f);
                    warningPosition = new Vector2(bounds.xMax - 24f, laneY);
                    rotationZ = ArrowLeftZDegrees;
                }
            }
            else
            {
                float laneX = LaneAxisPosition(laneIndex);
                if (fromNegativeEdge)
                {
                    startPosition = new Vector2(laneX, bounds.yMax + 45f);
                    velocity = new Vector2(0f, -HazardSpeed);
                    warningPosition = new Vector2(laneX, bounds.yMax - 24f);
                    rotationZ = ArrowDownZDegrees;
                }
                else
                {
                    startPosition = new Vector2(laneX, bounds.yMin - 45f);
                    velocity = new Vector2(0f, HazardSpeed);
                    warningPosition = new Vector2(laneX, bounds.yMin + 24f);
                    rotationZ = ArrowUpZDegrees;
                }
            }

            SpawnHazardAt(startPosition, velocity * ObjectSpeedScale, warningPosition, rotationZ, TelegraphSeconds);
        }

        private void SpawnHazardAt(Vector2 startPosition, Vector2 velocity, Vector2 warningPosition, float rotationZ, float telegraphSeconds)
        {
            StageSprite sprite = pool.Rent();
            bool telegraph = telegraphSeconds > 0f && stage.WarningSprite != null;
            Sprite activeSprite = stage.SpawnTemplate.Art;
            sprite.Position = telegraph ? warningPosition : startPosition;
            sprite.SizePx = telegraph ? WarningSize : HazardSize;
            sprite.RotationZ = telegraph ? WarningRotationZDegrees : rotationZ;
            sprite.SetArt(telegraph ? stage.WarningSprite : activeSprite, new Color(1f, 0.28f, 0.6f));

            hazards.Add(new HazardState
            {
                Sprite = sprite,
                Velocity = velocity,
                TelegraphRemaining = telegraph ? telegraphSeconds : 0f,
                ActiveStartPosition = startPosition,
                ActiveRotationZ = rotationZ,
                ActiveSprite = activeSprite
            });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float LaneAxisPosition(int laneIndex)
        {
            int clamped = Mathf.Clamp(laneIndex, 0, LaneCenterFractions.Length - 1);
            float fraction = LaneCenterFractions[clamped];
            float span = verticalControl ? VerticalLaneSpan : horizontalLaneSpan;
            return (fraction - 0.5f) * span;
        }

        private void RefreshPlayerPosition()
        {
            if (stage == null)
            {
                return;
            }

            stage.Player.Position = verticalControl
                ? new Vector2(0f, LaneAxisPosition(lane.CurrentLane))
                : new Vector2(LaneAxisPosition(lane.CurrentLane), 0f);
        }

        /// <summary>The WS variant turns the board and the player on their side.</summary>
        private void ApplyShape()
        {
            if (stage == null)
            {
                return;
            }

            if (verticalControl)
            {
                stage.Board.SizePx = stage.VerticalBoardSizePx;
                stage.Board.RotationZ = 90f;
                stage.Player.SizePx = stage.VerticalPlayerSizePx;
            }

            stage.Player.RotationZ = 0f;
        }

        private void RefreshPlayerVisual()
        {
            if (stage == null)
            {
                return;
            }

            bool hit = damageFlash > 0f;
            Sprite sprite = hit && stage.PlayerHitSprite != null ? stage.PlayerHitSprite : playerSprite;
            Color fallback = hit ? new Color(1f, 0.28f, 0.36f) : verticalControl ? new Color(0.95f, 0.35f, 1f) : new Color(0.35f, 0.9f, 1f);
            stage.Player.SetArt(sprite, fallback);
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
            lane.Reset();
            damageFlash = 0f;
            inputCooldown = 0f;
            ApplyShape();
            RefreshPlayerPosition();
            RefreshPlayerVisual();
        }

        private static void ActivateHazard(HazardState hazard)
        {
            hazard.Sprite.Position = hazard.ActiveStartPosition;
            hazard.Sprite.SizePx = HazardSize;
            hazard.Sprite.RotationZ = hazard.ActiveRotationZ;
            hazard.Sprite.SetArt(hazard.ActiveSprite, new Color(1f, 0.28f, 0.6f));
        }
    }
}
