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
        private const float DefaultLaneSpan = 500f;
        private const float VerticalLaneSpan = 380f;
        private static readonly Vector2 VerticalPlayerSize = new(28f, 68f);
        private static readonly Vector2 HorizontalPlayerSize = new(88f, 36f);
        private static readonly Vector2 HazardSize = new(34f, 46f);
        private static readonly Vector2 WarningSize = new(38f, 38f);

        private sealed class HazardState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
            public Image Graphic;
            public float TelegraphRemaining;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public Sprite ActiveSprite;
        }

        private readonly List<HazardState> hazards = new();
        private readonly LaneGridModel lane = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private Image backgroundImage;
        private GameObject hazardTemplate;
        private GameAudioService audioService;
        private Key leftKey = Key.A;
        private Key rightKey = Key.D;
        private bool verticalControl;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;
        private Sprite playerSprite;
        private Sprite playerHitSprite;
        private Sprite hazardSprite;
        private Sprite warningSprite;

        public int CurrentLane => lane.CurrentLane;
        public int ActiveHazardCount => hazards.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public float PlayerZRotation => player == null ? 0f : player.localEulerAngles.z;

        public void ConfigureView(
            RectTransform area,
            RectTransform playerRect,
            Image graphic,
            GameObject obstaclePrefab,
            Key moveNegative,
            Key movePositive,
            bool vertical,
            GameAudioService audio,
            Image backgroundGraphic = null,
            Sprite normalPlayer = null,
            Sprite damagedPlayer = null,
            Sprite hazard = null,
            Sprite telegraphSprite = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = graphic;
            backgroundImage = backgroundGraphic;
            hazardTemplate = obstaclePrefab;
            leftKey = moveNegative;
            rightKey = movePositive;
            verticalControl = vertical;
            audioService = audio;
            playerSprite = normalPlayer;
            playerHitSprite = damagedPlayer;
            hazardSprite = hazard;
            warningSprite = telegraphSprite;
            ApplyPlayerShape();
            RefreshPlayerVisual();
            RefreshPlayerPosition();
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
                SpawnHazard(Random.Range(0, LaneGridModel.LaneCount), Random.value < 0.5f);
                spawnTimer = Random.Range(SpawnIntervalMin, SpawnIntervalMax) * SpawnIntervalScale;
            }

            Rect bounds = playArea.rect;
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
            if (hazardTemplate == null || Context.Pool == null)
            {
                return;
            }

            Rect bounds = playArea.rect;
            bool spawnFromNegativeEdge = fromNegativeEdge;
            Vector2 startPosition;
            Vector2 velocity;
            Vector2 warningPosition;
            float rotationZ;
            if (verticalControl)
            {
                float laneY = LaneY(laneIndex);
                if (spawnFromNegativeEdge)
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
                float laneX = LaneX(laneIndex);
                if (spawnFromNegativeEdge)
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
            GameObject instance = Context.Pool.Rent(hazardTemplate, playArea);
            RectTransform rect = instance.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = telegraphSeconds > 0f && warningSprite != null ? warningPosition : startPosition;
            rect.sizeDelta = telegraphSeconds > 0f && warningSprite != null ? WarningSize : HazardSize;
            rect.localEulerAngles = new Vector3(0f, 0f, telegraphSeconds > 0f && warningSprite != null ? WarningRotationZDegrees : rotationZ);
            Image graphic = instance.GetComponent<Image>();
            if (graphic != null)
            {
                graphic.sprite = telegraphSeconds > 0f && warningSprite != null ? warningSprite : hazardSprite;
                graphic.preserveAspect = graphic.sprite != null;
                graphic.color = graphic.sprite != null ? Color.white : new Color(1f, 0.28f, 0.6f);
            }

            hazards.Add(new HazardState
            {
                Instance = instance,
                Rect = rect,
                Velocity = velocity,
                Graphic = graphic,
                TelegraphRemaining = telegraphSeconds > 0f && warningSprite != null ? telegraphSeconds : 0f,
                ActiveStartPosition = startPosition,
                ActiveRotationZ = rotationZ,
                ActiveSprite = hazardSprite
            });
            audioService?.PlayAvoidObjectSpawn();
        }

        private float LaneX(int laneIndex)
        {
            return LaneAxisPosition(laneIndex);
        }

        private float LaneY(int laneIndex)
        {
            return LaneAxisPosition(laneIndex);
        }

        private float LaneAxisPosition(int laneIndex)
        {
            int clamped = Mathf.Clamp(laneIndex, 0, LaneCenterFractions.Length - 1);
            float fraction = LaneCenterFractions[clamped];
            float span = LaneSpan();
            return (fraction - 0.5f) * span;
        }

        private float LaneSpan()
        {
            if (backgroundImage != null)
            {
                return verticalControl ? VerticalLaneSpan : backgroundImage.rectTransform.rect.width;
            }

            return verticalControl ? VerticalLaneSpan : DefaultLaneSpan;
        }

        private void RefreshPlayerPosition()
        {
            if (playArea == null || player == null)
            {
                return;
            }

            player.anchoredPosition = verticalControl
                ? new Vector2(0f, LaneY(lane.CurrentLane))
                : new Vector2(LaneX(lane.CurrentLane), 0f);
        }

        private void ApplyPlayerShape()
        {
            if (player == null)
            {
                return;
            }

            player.sizeDelta = verticalControl ? VerticalPlayerSize : HorizontalPlayerSize;
            player.localEulerAngles = Vector3.zero;
        }

        private void RefreshPlayerVisual()
        {
            if (playerImage == null)
            {
                return;
            }

            bool hit = damageFlash > 0f;
            Sprite sprite = hit && playerHitSprite != null ? playerHitSprite : playerSprite;
            playerImage.sprite = sprite;
            playerImage.preserveAspect = sprite != null;
            playerImage.color = sprite != null
                ? Color.white
                : hit ? new Color(1f, 0.28f, 0.36f) : verticalControl ? new Color(0.95f, 0.35f, 1f) : new Color(0.35f, 0.9f, 1f);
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
                hazard.Rect.localScale = Vector3.one;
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
            lane.Reset();
            damageFlash = 0f;
            inputCooldown = 0f;
            ApplyPlayerShape();
            RefreshPlayerPosition();
            RefreshPlayerVisual();
        }

        private static void ActivateHazard(HazardState hazard)
        {
            hazard.Rect.anchoredPosition = hazard.ActiveStartPosition;
            hazard.Rect.sizeDelta = HazardSize;
            hazard.Rect.localEulerAngles = new Vector3(0f, 0f, hazard.ActiveRotationZ);
            if (hazard.Graphic == null)
            {
                return;
            }

            hazard.Graphic.sprite = hazard.ActiveSprite;
            hazard.Graphic.preserveAspect = hazard.ActiveSprite != null;
            hazard.Graphic.color = hazard.ActiveSprite != null ? Color.white : new Color(1f, 0.28f, 0.6f);
        }
    }
}
