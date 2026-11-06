using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// A fruit-catching game: the player slides a bowl to catch fruit falling from above (or, in the side variants,
    /// flying in from the left). The scene is a world stage (<see cref="CatchStageView"/>) rendered into the slot by a
    /// <see cref="WorldStageHost"/>; every collider is a circle and a catch is two circles overlapping. All movement
    /// is in reference pixels (1 world unit = 100 pixels), the same numbers as the Scratch-based tuning.
    /// </summary>
    public sealed class CatchMinigameModule : MinigameModuleBase
    {
        private const float SpawnInterval = 3f;
        private const float ItemSpeed = 157.5f;
        private const float CatcherInputMultiplier = 2f;
        private const float MissHoldSeconds = 0.5f;
        private const float CatchPullSeconds = 0.16f;
        private const float BowlBounceSeconds = 0.28f;
        /// <summary>The bowl opens upward; +90° Z opens left for the side-catch variants.</summary>
        private const float SideFacingZDegrees = 90f;
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;

        private sealed class FallingItem
        {
            public GameObject Instance;
            public Transform Tf;
            public SpriteRenderer Renderer;
            public CircleCollider2D Shape;
            public float Speed;
            public float SizePx;
            public float Spin;
            public float MissFeedbackRemaining;
            public bool MissResolved;
            public float CaughtRemaining;
            public Vector3 CaughtFrom;
            public Vector3 CaughtScale;
        }

        private readonly List<FallingItem> items = new();
        private readonly Stack<FallingItem> idleItems = new();
        private readonly DodgeMovementModel movement = new();
        private WorldStageHost host;
        private CatchStageView stage;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private bool verticalControl;
        private float spawnTimer;
        private int caught;
        private float bowlBounceRemaining;
        private Vector3 bowlBaseScale = Vector3.one;

        public int CaughtCount => caught;
        public bool UsesVerticalPlayAxis => verticalControl;
        public int ActiveItemCount => items.Count;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 CatcherPosition => stage != null ? (Vector2)stage.Catcher.transform.localPosition / Px : Vector2.zero;

        public bool TryGetFirstItemPosition(out Vector2 position)
        {
            if (items.Count == 0)
            {
                position = default;
                return false;
            }

            position = (Vector2)items[0].Tf.localPosition / Px;
            return true;
        }

        public void ConfigureStage(WorldStageHost stageHost, CatchStageView view, Key negative, Key positive, bool vertical,
            GameAudioService audio)
        {
            host = stageHost;
            stage = view;
            leftKey = negative;
            rightKey = positive;
            verticalControl = vertical;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            bowlBaseScale = stage.Catcher.transform.localScale;
            ApplyOrientation();
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || stage == null || host == null) return;
            Rect bounds = host.BoundsPx;
            UpdateCatcher(deltaTime, horizontalInput, bounds);

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnItem(bounds);
                spawnTimer = SpawnInterval * SpawnIntervalScale;
            }

            for (int index = items.Count - 1; index >= 0; index--)
            {
                FallingItem item = items[index];
                if (item.CaughtRemaining > 0f)
                {
                    // The caught fruit is pulled into the bowl and shrinks away.
                    item.CaughtRemaining -= deltaTime;
                    float pull = 1f - Mathf.Clamp01(item.CaughtRemaining / CatchPullSeconds);
                    item.Tf.position = Vector3.Lerp(item.CaughtFrom, stage.Catcher.transform.position, pull);
                    item.Tf.localScale = item.CaughtScale * (1f - 0.85f * pull);
                    if (item.CaughtRemaining <= 0f)
                    {
                        ReturnItem(index);
                    }
                    continue;
                }

                if (item.MissFeedbackRemaining > 0f)
                {
                    item.MissFeedbackRemaining -= deltaTime;
                    float fade = Mathf.Clamp01(item.MissFeedbackRemaining / MissHoldSeconds);
                    item.Renderer.color = new Color(1f, 1f, 1f, fade);
                    if (item.MissFeedbackRemaining <= 0f)
                    {
                        ReturnItem(index);
                    }
                    continue;
                }

                item.Tf.localPosition += (Vector3)((verticalControl ? Vector2.right : Vector2.down) * (item.Speed * deltaTime * Px));
                item.Tf.Rotate(0f, 0f, item.Spin * deltaTime);

                if (!item.MissResolved && SpriteHitShape.Overlaps(stage.CatcherShape, item.Shape))
                {
                    caught++;
                    audioService?.PlayFruitCatch();
                    Burst(stage.CatchSparkle, item.Tf.position, 12);
                    Burst(stage.CatchRing, item.Tf.position, 1);
                    item.Shape.enabled = false;
                    item.CaughtRemaining = CatchPullSeconds;
                    item.CaughtFrom = item.Tf.position;
                    item.CaughtScale = item.Tf.localScale;
                    bowlBounceRemaining = BowlBounceSeconds;
                    continue;
                }

                if (!item.MissResolved && HasHitFloor(item, bounds))
                {
                    ResolveMiss(item, bounds);
                }
            }

            TickBowlBounce(deltaTime);
        }

        /// <summary>The bowl squashes and springs back when it catches a fruit.</summary>
        private void TickBowlBounce(float deltaTime)
        {
            Transform bowl = stage.Catcher.transform;
            if (bowlBounceRemaining <= 0f)
            {
                bowl.localScale = bowlBaseScale;
                return;
            }

            bowlBounceRemaining = Mathf.Max(0f, bowlBounceRemaining - deltaTime);
            float t = 1f - bowlBounceRemaining / BowlBounceSeconds;
            float wave = Mathf.Sin(Mathf.PI * t);
            bowl.localScale = new Vector3(bowlBaseScale.x * (1f + 0.12f * wave), bowlBaseScale.y * (1f - 0.12f * wave), bowlBaseScale.z);
        }

        private void UpdateCatcher(float deltaTime, float horizontalInput, Rect bounds)
        {
            Vector2 position = (Vector2)stage.Catcher.transform.localPosition / Px;
            float moveHalf = stage.CatcherSizePx.x * 0.5f;
            float depthHalf = stage.CatcherSizePx.y * 0.5f + 4f;
            float lower = verticalControl ? bounds.yMin + moveHalf : bounds.xMin + moveHalf;
            float upper = verticalControl ? bounds.yMax - moveHalf : bounds.xMax - moveHalf;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper, CatcherInputMultiplier);
            if (verticalControl)
            {
                // The bowl sits on the right edge; fruit travels left → right into the open bowl.
                position.x = bounds.xMax - depthHalf;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + depthHalf;
            }

            stage.Catcher.transform.localPosition = new Vector3(position.x * Px, position.y * Px, 0f);
        }

        private void ResolveMiss(FallingItem item, Rect bounds)
        {
            item.MissResolved = true;
            Context.ApplyDamage(Random.Range(4, 7));
            audioService?.PlayTargetObjectPlayerHit();
            if (!IsRunning)
            {
                return;
            }

            Vector3 pos = item.Tf.localPosition;
            float half = item.SizePx * 0.5f * Px;
            if (verticalControl)
            {
                pos.x = bounds.xMax * Px - half;
            }
            else
            {
                pos.y = bounds.yMin * Px + half;
            }

            item.Tf.localPosition = pos;
            // Splat on the floor: squash flat, fade out, and spray juice.
            item.Tf.localRotation = Quaternion.identity;
            Vector3 scale = item.Tf.localScale;
            item.Tf.localScale = verticalControl ? new Vector3(scale.x * 0.55f, scale.y * 1.25f, 1f) : new Vector3(scale.x * 1.25f, scale.y * 0.55f, 1f);
            Burst(stage.MissSplat, item.Tf.position, 10);
            item.MissFeedbackRemaining = MissHoldSeconds;
        }

        private bool HasHitFloor(FallingItem item, Rect bounds)
        {
            Vector2 position = (Vector2)item.Tf.localPosition / Px;
            return verticalControl
                ? position.x >= bounds.xMax - item.SizePx * 0.45f
                : position.y <= bounds.yMin + item.SizePx * 0.45f;
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 0.4f * SpawnIntervalScale;
        }

        protected override void OnGameStopped() => ReturnAll();
        protected override void OnGameReset() => ResetView();

        private void OnDestroy()
        {
            // The stage is destroyed by its host; nothing of this module lives outside it.
            items.Clear();
            idleItems.Clear();
        }

        private FallingItem RentItem()
        {
            if (idleItems.Count > 0)
            {
                FallingItem idle = idleItems.Pop();
                idle.Instance.SetActive(true);
                return idle;
            }

            GameObject instance = Instantiate(stage.FruitTemplate.gameObject, stage.transform);
            instance.name = "Fruit";
            instance.SetActive(true);
            return new FallingItem
            {
                Instance = instance,
                Tf = instance.transform,
                Renderer = instance.GetComponent<SpriteRenderer>(),
                Shape = instance.GetComponent<CircleCollider2D>()
            };
        }

        private void SpawnItem(Rect bounds)
        {
            if (stage.FruitTemplate == null) return;
            FallingItem item = RentItem();
            Sprite sprite = stage.Fruits.Length > 0 ? stage.Fruits[Random.Range(0, stage.Fruits.Length)] : stage.FruitTemplate.sprite;
            item.Renderer.sprite = sprite;
            item.Renderer.color = Color.white;
            item.SizePx = stage.FruitSizePx * Random.Range(0.85f, 1.15f);
            FlightStageView.FitToSize(item.Tf, sprite, new Vector2(item.SizePx, item.SizePx));
            // A circle around the fruit: half of its longest side, shrunk a little so a graze is a miss.
            Vector2 native = sprite != null ? sprite.rect.size / sprite.pixelsPerUnit : Vector2.one;
            item.Shape.radius = Mathf.Max(native.x, native.y) * 0.5f * CatchStageView.FruitHitShrink;
            item.Shape.offset = Vector2.zero;
            item.Shape.enabled = true;
            item.Tf.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            item.Spin = Random.Range(-70f, 70f);
            item.Speed = ItemSpeed * ObjectSpeedScale;
            item.MissFeedbackRemaining = 0f;
            item.MissResolved = false;
            item.CaughtRemaining = 0f;

            // Spawn just outside the camera view so fruit enters from beyond the edge.
            Vector2 spawn = verticalControl
                ? new Vector2(bounds.xMin - item.SizePx, Random.Range(bounds.yMin + 24f, bounds.yMax - 24f))
                : new Vector2(Random.Range(bounds.xMin + 24f, bounds.xMax - 24f), bounds.yMax + item.SizePx);
            item.Tf.localPosition = new Vector3(spawn.x * Px, spawn.y * Px, 0f);
            items.Add(item);
            audioService?.PlayFruitSpawn();
        }

        private void ReturnItem(int index)
        {
            FallingItem item = items[index];
            items.RemoveAt(index);
            item.Shape.enabled = false;
            item.Instance.SetActive(false);
            idleItems.Push(item);
        }

        private void ReturnAll()
        {
            for (int index = items.Count - 1; index >= 0; index--) ReturnItem(index);
        }

        private void ResetView()
        {
            ReturnAll();
            movement.Reset();
            caught = 0;
            bowlBounceRemaining = 0f;
            if (stage != null) stage.Catcher.transform.localScale = bowlBaseScale;
            ApplyOrientation();
            if (stage != null && host != null)
            {
                Rect bounds = host.BoundsPx;
                float depthHalf = stage.CatcherSizePx.y * 0.5f + 4f;
                Vector2 home = verticalControl ? new Vector2(bounds.xMax - depthHalf, 0f) : new Vector2(0f, bounds.yMin + depthHalf);
                stage.Catcher.transform.localPosition = new Vector3(home.x * Px, home.y * Px, 0f);
            }
        }

        private void ApplyOrientation()
        {
            if (stage == null) return;
            stage.Catcher.transform.localEulerAngles = new Vector3(0f, 0f, verticalControl ? SideFacingZDegrees : 0f);
        }

        private static void Burst(ParticleSystem system, Vector3 position, int count)
        {
            if (system == null) return;
            system.transform.position = position;
            system.Emit(count);
        }
    }
}
