using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using Multitask.UI;
using Nobi.UiRoundedCorners;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Archery: hold the action key to draw the bow (the longer, the faster the arrow; full draw waits for you to
    /// let go), loose the arrow to the left at several targets sliding up and down. A hit scores 1–10 by how close to
    /// the centre it lands; the hit target vanishes and comes back a few seconds later. The player starts with 10
    /// points that drain by one per <see cref="ArcheryStageView.ScoreDrainSeconds"/>; reaching 0 costs health once and resets the score to 5.
    /// The scene is a world stage (<see cref="ArcheryStageView"/>) rendered into the slot by a <see cref="WorldStageHost"/>.
    /// All movement is in reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class ArcheryMinigameModule : MinigameModuleBase
    {
        public readonly struct TargetSnapshot
        {
            public TargetSnapshot(Vector2 position, Vector2 velocity, float radius)
            {
                Position = position;
                Velocity = velocity;
                Radius = radius;
            }

            public Vector2 Position { get; }
            public Vector2 Velocity { get; }
            public float Radius { get; }
        }

        private enum TargetPhase
        {
            Active,
            Dying,
            Hidden,
            Spawning
        }

        private sealed class Target
        {
            public GameObject Instance;
            public Transform Tf;
            public SpriteRenderer Renderer;
            public CircleCollider2D Shape;
            public GameObject StuckArrow;
            public float Speed;
            public int Direction;
            public float Timer;
            public TargetPhase Phase;
        }

        private sealed class Pop
        {
            public RectTransform Rect;
            public Image Back;
            public TMP_Text Label;
            public float Remaining;
            public float Duration;
            public float BaseAlpha;
            public Vector2 Start;
        }

        public const float MaxChargeSeconds = 1.2f;
        public const float MinArrowSpeed = 420f;
        public const float MaxArrowSpeed = 1100f;
        public const int StartScore = 10;
        public const int ScoreCap = 20;
        public const int ScoreAfterReset = 5;
        public const float TargetRespawnSeconds = 4f;

        private const float CooldownSeconds = 0.15f;
        private const float PullBackPx = 18f;
        private const float DyingSeconds = 0.3f;
        private const float SpawningSeconds = 0.25f;
        private const float RecoilSeconds = 0.14f;
        private const float ShakeSeconds = 0.18f;
        private const float PopSeconds = 0.75f;
        /// <summary>Bow and arrow pictures point up; +90° Z aims them left.</summary>
        private const float LeftFacingZDegrees = 90f;
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;
        private static readonly float[] ColumnSpeeds = { 95f, 70f, 110f, 80f, 100f };

        private readonly List<Target> targets = new();
        private readonly List<Pop> pops = new();
        private WorldStageHost host;
        private ArcheryStageView stage;
        private GameAudioService audioService;
        private Key actionKey;
        private float charge;
        private float cooldown;
        private bool actionWasHeld;
        private bool arrowFlying;
        private float arrowSpeed;
        private int score = StartScore;
        private float scoreTimer;
        private int hits;
        private float hitStopRemaining;
        private float recoilRemaining;
        private float shakeRemaining;
        private float shakeAmplitude;
        private float scorePunch;
        private float sparkleTimer;
        private Image scoreBack;
        private TMP_Text scoreText;

        public int Score => score;
        public int HitCount => hits;
        public int LastHitPoints { get; private set; }
        public float ChargeNormalized => Mathf.Clamp01(charge / MaxChargeSeconds);
        public bool ArrowFlying => arrowFlying;
        public bool ArrowRestingOnBow => stage != null && !arrowFlying;
        public float CurrentArrowSpeed => arrowSpeed;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 BowPositionPx => BowRestPosition();
        public Vector2 ArrowPositionPx => stage != null ? (Vector2)stage.Arrow.transform.localPosition / Px : Vector2.zero;
        public float TargetRadiusPx => stage != null ? stage.TargetSizePx * 0.5f : 0f;
        public int ActiveTargetCount
        {
            get
            {
                int count = 0;
                foreach (Target target in targets)
                {
                    if (target.Phase == TargetPhase.Active) count++;
                }

                return count;
            }
        }

        public void ConfigureStage(WorldStageHost stageHost, ArcheryStageView view, Key key, GameAudioService audio)
        {
            host = stageHost;
            stage = view;
            actionKey = key;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            BuildUi();
            ApplyStaticLayout();
        }

        /// <summary>Copies the targets that can be hit right now (positions in reference pixels), for bots that play the game.</summary>
        public void CopyTargets(List<TargetSnapshot> into)
        {
            into.Clear();
            foreach (Target target in targets)
            {
                if (target.Phase != TargetPhase.Active)
                {
                    continue;
                }

                into.Add(new TargetSnapshot((Vector2)target.Tf.localPosition / Px, new Vector2(0f, target.Direction * target.Speed), TargetRadiusPx));
            }
        }

        private void Update()
        {
            if (!HasGameplayInput)
            {
                return;
            }

            bool held = Context.Input.IsKeyHeld(actionKey);
            TickGame(Time.deltaTime, held, Context.Input.WasKeyReleasedThisFrame(actionKey));
        }

        public void TickGame(float deltaTime, bool held, bool released)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            if (hitStopRemaining > 0f)
            {
                // A tiny freeze on a hit so it lands with weight.
                hitStopRemaining -= deltaTime;
                UpdateVisuals(deltaTime, held);
                return;
            }

            cooldown = Mathf.Max(0f, cooldown - deltaTime);
            UpdateTargets(deltaTime);
            UpdateScore(deltaTime);
            if (!IsRunning)
            {
                return;
            }

            UpdateArrow(deltaTime);

            if (!arrowFlying && cooldown <= 0f)
            {
                if (held)
                {
                    // Full draw waits: it never looses by itself.
                    charge = Mathf.Min(MaxChargeSeconds, charge + deltaTime);
                }
                else if ((released || actionWasHeld) && charge > 0f)
                {
                    FireArrow();
                }
            }

            actionWasHeld = held;
            audioService?.SetArcheryCharge(held && !arrowFlying && cooldown <= 0f ? ChargeNormalized : 0f);
            UpdateVisuals(deltaTime, held);
        }

        protected override void OnGameStarted() => ResetView();

        protected override void OnGameStopped()
        {
            actionWasHeld = false;
            cooldown = 0f;
            charge = 0f;
            arrowFlying = false;
            audioService?.SetArcheryCharge(0f);
            if (stage != null)
            {
                stage.Arrow.gameObject.SetActive(true);
                if (stage.ArrowTrail != null) stage.ArrowTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        protected override void OnGameReset() => ResetView();

        private void OnDestroy()
        {
            audioService?.SetArcheryCharge(0f);
        }

        // ---- Layout ---------------------------------------------------------------------------------------

        private float BowHalfExtent()
        {
            return Mathf.Max(stage.BowSizePx.x, stage.BowSizePx.y) * 0.5f + 4f;
        }

        private Vector2 BowRestPosition()
        {
            if (host == null || stage == null)
            {
                return Vector2.zero;
            }

            return new Vector2(host.BoundsPx.xMax - BowHalfExtent(), 0f);
        }

        private float ArrowLengthPx()
        {
            return Mathf.Max(stage.ArrowSizePx.x, stage.ArrowSizePx.y);
        }

        private void ApplyStaticLayout()
        {
            if (stage == null || host == null)
            {
                return;
            }

            stage.Bow.transform.localRotation = Quaternion.Euler(0f, 0f, LeftFacingZDegrees);
            stage.Arrow.transform.localRotation = Quaternion.Euler(0f, 0f, LeftFacingZDegrees);
            Vector2 bow = BowRestPosition();
            stage.Bow.transform.localPosition = new Vector3(bow.x * Px, bow.y * Px, 0f);
            PlaceArrowOnBow(0f);
        }

        private void PlaceArrowOnBow(float pullPx)
        {
            Vector2 bow = BowRestPosition();
            float reach = Mathf.Max(stage.BowSizePx.x, stage.BowSizePx.y) * 0.2f;
            Vector2 position = bow + new Vector2(-reach + pullPx, 0f);
            stage.Arrow.transform.localPosition = new Vector3(position.x * Px, position.y * Px, 0f);
        }

        // ---- Targets --------------------------------------------------------------------------------------

        private void BuildTargets()
        {
            foreach (Target old in targets)
            {
                if (old.Instance != null) DestroySafe(old.Instance);
            }

            targets.Clear();
            if (stage.TargetTemplate == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            float radius = stage.TargetSizePx * 0.5f;
            float left = bounds.xMin + radius + 30f;
            float right = Mathf.Max(left, BowRestPosition().x - BowHalfExtent() - radius - 90f);
            int targetCount = Mathf.Max(1, stage.TargetCount);
            for (int index = 0; index < targetCount; index++)
            {
                GameObject instance = Instantiate(stage.TargetTemplate.gameObject, stage.transform);
                instance.name = "Target";
                instance.SetActive(true);
                var target = new Target
                {
                    Instance = instance,
                    Tf = instance.transform,
                    Renderer = instance.GetComponent<SpriteRenderer>(),
                    Shape = instance.GetComponent<CircleCollider2D>(),
                    Speed = ColumnSpeeds[index % ColumnSpeeds.Length],
                    Direction = index % 2 == 0 ? 1 : -1,
                    Phase = TargetPhase.Active
                };
                float x = Mathf.Lerp(left, right, targetCount > 1 ? index / (float)(targetCount - 1) : 0f);
                float y = Random.Range(bounds.yMin + radius, bounds.yMax - radius);
                target.Tf.localPosition = new Vector3(x * Px, y * Px, 0f);
                FlightStageView.FitToSize(target.Tf, target.Renderer.sprite, new Vector2(stage.TargetSizePx, stage.TargetSizePx));
                targets.Add(target);
            }
        }

        private float BaseTargetScale(Target target)
        {
            Sprite sprite = target.Renderer.sprite;
            Vector2 native = sprite != null ? sprite.rect.size / sprite.pixelsPerUnit : Vector2.one;
            return stage.TargetSizePx * Px / Mathf.Max(native.x, native.y);
        }

        private void UpdateTargets(float deltaTime)
        {
            Rect bounds = host.BoundsPx;
            float radius = stage.TargetSizePx * 0.5f;
            foreach (Target target in targets)
            {
                switch (target.Phase)
                {
                    case TargetPhase.Active:
                        MoveTarget(target, deltaTime, bounds, radius);
                        break;
                    case TargetPhase.Spawning:
                    {
                        target.Timer -= deltaTime;
                        float t = 1f - Mathf.Clamp01(target.Timer / SpawningSeconds);
                        float eased = 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
                        float scale = BaseTargetScale(target) * Mathf.Max(0.01f, eased);
                        target.Tf.localScale = new Vector3(scale, scale, 1f);
                        target.Renderer.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 2f));
                        MoveTarget(target, deltaTime, bounds, radius);
                        if (target.Timer <= 0f)
                        {
                            target.Phase = TargetPhase.Active;
                            target.Tf.localScale = Vector3.one * BaseTargetScale(target);
                            target.Renderer.color = Color.white;
                        }

                        break;
                    }
                    case TargetPhase.Dying:
                        TickDying(target, deltaTime);
                        break;
                    case TargetPhase.Hidden:
                        target.Timer -= deltaTime;
                        if (target.Timer <= 0f)
                        {
                            Respawn(target, bounds, radius);
                        }

                        break;
                }
            }
        }

        private void MoveTarget(Target target, float deltaTime, Rect bounds, float radius)
        {
            Vector3 position = target.Tf.localPosition;
            float y = position.y / Px + target.Direction * target.Speed * ObjectSpeedScale * deltaTime;
            float minimum = bounds.yMin + radius;
            float maximum = bounds.yMax - radius;
            if (y > maximum)
            {
                y = maximum - (y - maximum);
                target.Direction = -1;
            }
            else if (y < minimum)
            {
                y = minimum + (minimum - y);
                target.Direction = 1;
            }

            position.y = Mathf.Clamp(y, minimum, maximum) * Px;
            target.Tf.localPosition = position;
        }

        private void TickDying(Target target, float deltaTime)
        {
            target.Timer -= deltaTime;
            float t = 1f - Mathf.Clamp01(target.Timer / DyingSeconds);
            // A quick swell, then shrink and spin away.
            float scale = t < 0.25f ? 1f + 0.2f * (t / 0.25f) : 1.2f * (1f - (t - 0.25f) / 0.75f);
            float baseScale = BaseTargetScale(target);
            target.Tf.localScale = Vector3.one * (baseScale * Mathf.Max(0f, scale));
            target.Tf.localRotation = Quaternion.Euler(0f, 0f, 240f * t);
            target.Renderer.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((t - 0.4f) / 0.6f));
            if (target.Timer <= 0f)
            {
                target.Phase = TargetPhase.Hidden;
                target.Timer = TargetRespawnSeconds * SpawnIntervalScale;
                target.Instance.SetActive(false);
                if (target.StuckArrow != null)
                {
                    DestroySafe(target.StuckArrow);
                    target.StuckArrow = null;
                }
            }
        }

        private void Respawn(Target target, Rect bounds, float radius)
        {
            float y = Random.Range(bounds.yMin + radius, bounds.yMax - radius);
            Vector3 position = target.Tf.localPosition;
            position.y = y * Px;
            target.Tf.localPosition = position;
            target.Tf.localRotation = Quaternion.identity;
            target.Direction = Random.value < 0.5f ? 1 : -1;
            target.Phase = TargetPhase.Spawning;
            target.Shape.enabled = true;
            target.Timer = SpawningSeconds;
            target.Tf.localScale = Vector3.one * 0.01f;
            target.Renderer.color = new Color(1f, 1f, 1f, 0f);
            target.Instance.SetActive(true);
            Burst(stage.RespawnPuff, target.Tf.position, 8);
            audioService?.PlayArcheryRespawn();
        }

        // ---- Score ----------------------------------------------------------------------------------------

        private void UpdateScore(float deltaTime)
        {
            float drainSeconds = Mathf.Max(0.05f, stage.ScoreDrainSeconds);
            scoreTimer += deltaTime;
            while (scoreTimer >= drainSeconds)
            {
                scoreTimer -= drainSeconds;
                ChangeScore(-1);
                if (!IsRunning)
                {
                    return;
                }
            }
        }

        /// <summary>Changes the score. Reaching zero, by draining or by a penalty, costs health once and resets the score.</summary>
        private void ChangeScore(int delta)
        {
            if (delta == 0)
            {
                return;
            }

            score = Mathf.Min(ScoreCap, score + delta);
            scorePunch = 1f;
            if (score <= 0)
            {
                Context.ApplyDamage(Random.Range(4, 7));
                audioService?.PlayTargetObjectPlayerHit();
                score = ScoreAfterReset;
            }
        }

        // ---- Bow and arrow --------------------------------------------------------------------------------

        private void FireArrow()
        {
            arrowSpeed = Mathf.Lerp(MinArrowSpeed, MaxArrowSpeed, ChargeNormalized);
            audioService?.PlayArcheryRelease(ChargeNormalized);
            // Every arrow costs a point, so loosing at random does not pay.
            if (stage.ShotCost > 0)
            {
                ShowPenaltyPop(BowRestPosition() + new Vector2(-70f, 60f), stage.ShotCost);
            }

            ChangeScore(-stage.ShotCost);
            arrowFlying = true;
            cooldown = CooldownSeconds;
            recoilRemaining = RecoilSeconds;
            charge = 0f;
            PlaceArrowOnBow(0f);
            stage.Arrow.gameObject.SetActive(true);
            if (stage.ArrowTrail != null)
            {
                stage.ArrowTrail.Clear(true);
                stage.ArrowTrail.Play(true);
            }
        }

        private void RestArrowOnBow()
        {
            arrowFlying = false;
            if (stage.ArrowTrail != null)
            {
                stage.ArrowTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            PlaceArrowOnBow(0f);
        }

        private void UpdateArrow(float deltaTime)
        {
            if (!arrowFlying)
            {
                return;
            }

            Physics2D.SyncTransforms();
            Transform arrow = stage.Arrow.transform;
            float travel = arrowSpeed * deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(travel / 6f));
            float step = travel / steps;
            float halfLength = ArrowLengthPx() * 0.5f;
            for (int index = 0; index < steps; index++)
            {
                float previousTipX = arrow.localPosition.x / Px - halfLength;
                arrow.localPosition += Vector3.left * (step * Px);
                float tipX = arrow.localPosition.x / Px - halfLength;
                float tipY = arrow.localPosition.y / Px;
                Target hit = FindHitTarget(previousTipX, tipX, tipY);
                if (hit != null)
                {
                    // The arrow lands on the face of the target: its height above or below the centre decides the points.
                    float centerX = hit.Tf.localPosition.x / Px;
                    arrow.localPosition = new Vector3((centerX + halfLength) * Px, arrow.localPosition.y, 0f);
                    ResolveHit(hit, new Vector2(centerX, tipY));
                    return;
                }
            }

            if (arrow.localPosition.x / Px < host.BoundsPx.xMin - ArrowLengthPx())
            {
                // Missed everything: it costs points.
                RestArrowOnBow();
                if (stage.MissPenalty > 0)
                {
                    ShowPenaltyPop(new Vector2(host.BoundsPx.xMin + 70f, arrow.localPosition.y / Px), stage.MissPenalty);
                }

                ChangeScore(-stage.MissPenalty);
            }
        }

        /// <summary>The target whose face the arrow tip reaches during this step: it crosses the centre line of the target inside its circle.</summary>
        private Target FindHitTarget(float previousTipX, float tipX, float tipY)
        {
            Target best = null;
            float bestX = float.MinValue;
            foreach (Target target in targets)
            {
                if (target.Phase != TargetPhase.Active)
                {
                    continue;
                }

                float centerX = target.Tf.localPosition.x / Px;
                if (previousTipX < centerX || tipX >= centerX)
                {
                    continue;
                }

                Vector3 face = stage.transform.TransformPoint(new Vector3(centerX * Px, tipY * Px, 0f));
                if (target.Shape.OverlapPoint(face) && centerX > bestX)
                {
                    bestX = centerX;
                    best = target;
                }
            }

            return best;
        }

        private void ResolveHit(Target target, Vector2 tipPx)
        {
            Vector2 center = (Vector2)target.Tf.localPosition / Px;
            float distance01 = Vector2.Distance(tipPx, center) / (stage.TargetSizePx * 0.5f);
            int points = Mathf.Clamp(10 - Mathf.FloorToInt(distance01 * 10f), 1, 10);
            LastHitPoints = points;
            hits++;
            score = Mathf.Min(ScoreCap, score + points);
            scorePunch = 1f;

            // The arrow stays stuck in the target while it shrinks away; a new one is ready on the bow.
            GameObject stuck = Instantiate(stage.Arrow.gameObject, target.Tf);
            stuck.name = "StuckArrow";
            foreach (ParticleSystem system in stuck.GetComponentsInChildren<ParticleSystem>())
            {
                DestroySafe(system.gameObject);
            }

            stuck.transform.position = stage.Arrow.transform.position;
            stuck.transform.rotation = stage.Arrow.transform.rotation;
            target.StuckArrow = stuck;
            target.Phase = TargetPhase.Dying;
            target.Timer = DyingSeconds;
            target.Shape.enabled = false;

            Vector3 impact = stage.transform.TransformPoint(new Vector3(tipPx.x * Px, tipPx.y * Px, 0f));
            Burst(stage.HitBurst, impact, 6 + points);
            if (points >= 10)
            {
                Burst(stage.BullseyeBurst, impact, 18);
            }

            audioService?.PlayArcheryHit(points);
            hitStopRemaining = points >= 10 ? 0.08f : 0.04f;
            shakeRemaining = ShakeSeconds;
            shakeAmplitude = 2f + points * 0.5f;
            ShowPop(center, points);
            RestArrowOnBow();
        }

        // ---- Visuals --------------------------------------------------------------------------------------

        private void UpdateVisuals(float deltaTime, bool held)
        {
            float charge01 = ChargeNormalized;
            bool atMax = charge01 >= 1f && !arrowFlying;

            // The bow draws through its pictures and trembles at full draw; it kicks back when loosed.
            Vector2 bowPosition = BowRestPosition();
            if (recoilRemaining > 0f)
            {
                recoilRemaining = Mathf.Max(0f, recoilRemaining - deltaTime);
                bowPosition.x += 9f * Mathf.Sin(Mathf.PI * (1f - recoilRemaining / RecoilSeconds));
            }

            if (atMax)
            {
                bowPosition += new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-1.5f, 1.5f));
                sparkleTimer -= deltaTime;
                if (sparkleTimer <= 0f)
                {
                    sparkleTimer = 0.1f;
                    Burst(stage.ChargeSparkle, stage.Bow.transform.position, 1);
                }
            }

            stage.Bow.transform.localPosition = new Vector3(bowPosition.x * Px, bowPosition.y * Px, 0f);
            if (stage.BowSprites.Length > 0)
            {
                int index = Mathf.Clamp(Mathf.FloorToInt(charge01 * stage.BowSprites.Length), 0, stage.BowSprites.Length - 1);
                if (stage.BowSprites[index] != null && stage.Bow.sprite != stage.BowSprites[index])
                {
                    stage.Bow.sprite = stage.BowSprites[index];
                }
            }

            if (!arrowFlying)
            {
                PlaceArrowOnBow(PullBackPx * charge01 + (bowPosition.x - BowRestPosition().x));
            }

            UpdateChargeBar(charge01, bowPosition);
            UpdateCameraShake(deltaTime);
            UpdateScoreUi(deltaTime);
            UpdatePops(deltaTime);
        }

        private void UpdateChargeBar(float charge01, Vector2 bowPosition)
        {
            if (stage.ChargeBack == null || stage.ChargeFill == null)
            {
                return;
            }

            bool visible = charge01 > 0f && !arrowFlying;
            stage.ChargeBack.gameObject.SetActive(visible);
            stage.ChargeFill.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            Vector2 size = stage.ChargeBarSizePx;
            Vector2 center = new Vector2(bowPosition.x - size.x * 0.5f - 8f, -(BowHalfExtent() + 18f));
            ArcheryStageView.SizeBar(stage.ChargeBack.transform, size + new Vector2(4f, 4f));
            stage.ChargeBack.transform.localPosition = new Vector3(center.x * Px, center.y * Px, 0f);
            ArcheryStageView.SizeBar(stage.ChargeFill.transform, new Vector2(Mathf.Max(1f, size.x * charge01), size.y));
            stage.ChargeFill.transform.localPosition = new Vector3((center.x - size.x * 0.5f + size.x * charge01 * 0.5f) * Px, center.y * Px, 0f);
            stage.ChargeFill.color = charge01 >= 1f
                ? Color.Lerp(new Color(1f, 0.35f, 0.2f), Color.white, Mathf.PingPong(Time.unscaledTime * 8f, 1f))
                : Color.Lerp(new Color(0.45f, 0.85f, 0.3f), new Color(1f, 0.75f, 0.1f), charge01);
        }

        private void UpdateCameraShake(float deltaTime)
        {
            if (stage.StageCamera == null)
            {
                return;
            }

            Vector3 position = new(0f, 0f, -10f);
            if (shakeRemaining > 0f)
            {
                shakeRemaining = Mathf.Max(0f, shakeRemaining - deltaTime);
                float strength = shakeAmplitude * (shakeRemaining / ShakeSeconds) * Px;
                position += new Vector3(Random.Range(-1f, 1f) * strength, Random.Range(-1f, 1f) * strength, 0f);
            }

            stage.StageCamera.transform.localPosition = position;
        }

        private void ResetView()
        {
            charge = 0f;
            cooldown = 0f;
            hits = 0;
            LastHitPoints = 0;
            actionWasHeld = false;
            arrowFlying = false;
            score = StartScore;
            scoreTimer = 0f;
            hitStopRemaining = 0f;
            recoilRemaining = 0f;
            shakeRemaining = 0f;
            scorePunch = 0f;
            audioService?.SetArcheryCharge(0f);
            foreach (Pop pop in pops)
            {
                pop.Remaining = 0f;
                pop.Rect.gameObject.SetActive(false);
            }

            ApplyStaticLayout();
            stage.Arrow.gameObject.SetActive(true);
            if (stage.ArrowTrail != null) stage.ArrowTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            BuildTargets();
            UpdateVisuals(0f, false);
        }

        // ---- Score and pop-up labels (UI over the picture) ------------------------------------------------

        private void BuildUi()
        {
            RectTransform area = host.Area;
            if (area == null)
            {
                return;
            }

            scoreBack = UiFactory.CreateRuntimeImage("ArcheryScoreBack", area, new Vector2(170f, 62f), new Color(0f, 0f, 0f, 0.55f));
            RectTransform backRect = scoreBack.rectTransform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(1f, 1f);
            backRect.pivot = new Vector2(1f, 1f);
            backRect.anchoredPosition = new Vector2(-14f, -14f);
            AddRounded(scoreBack, 16f);
            scoreText = UiFactory.CreateRuntimeText("ArcheryScoreText", scoreBack.transform, "점수 10", 38, Vector2.zero, Vector2.one, Color.white);
        }

        private static void AddRounded(Image image, float radius)
        {
            var rounded = image.gameObject.AddComponent<ImageWithRoundedCorners>();
            rounded.radius = radius;
            rounded.Validate();
            rounded.Refresh();
        }

        private void UpdateScoreUi(float deltaTime)
        {
            if (scoreText == null)
            {
                return;
            }

            scoreText.text = RuntimeFontProvider.FormatForDisplay($"점수 {score}");
            // Low scores warn in orange then red.
            scoreText.color = score <= 3 ? new Color(1f, 0.45f, 0.35f) : score <= 5 ? new Color(1f, 0.82f, 0.3f) : Color.white;
            scorePunch = Mathf.Max(0f, scorePunch - deltaTime * 5f);
            scoreBack.rectTransform.localScale = Vector3.one * (1f + 0.25f * scorePunch);
        }

        private void ShowPop(Vector2 positionPx, int points)
        {
            ShowPop(positionPx, points >= 10 ? "+10!" : $"+{points}", points >= 10 ? PopStyle.Perfect : PopStyle.Good);
        }

        private void ShowPenaltyPop(Vector2 positionPx, int amount)
        {
            ShowPop(positionPx, $"-{amount}", PopStyle.Penalty);
        }

        private enum PopStyle
        {
            Good,
            Perfect,
            Penalty
        }

        private void ShowPop(Vector2 positionPx, string text, PopStyle style)
        {
            RectTransform area = host.Area;
            if (area == null)
            {
                return;
            }

            Pop pop = null;
            foreach (Pop candidate in pops)
            {
                if (candidate.Remaining <= 0f)
                {
                    pop = candidate;
                    break;
                }
            }

            if (pop == null)
            {
                Image back = UiFactory.CreateRuntimeImage("ArcheryPop", area, new Vector2(120f, 48f), new Color(0f, 0f, 0f, 0.65f));
                AddRounded(back, 14f);
                TMP_Text label = UiFactory.CreateRuntimeText("Label", back.transform, "+10", 34, Vector2.zero, Vector2.one, Color.white);
                pop = new Pop { Rect = back.rectTransform, Back = back, Label = label };
                pops.Add(pop);
            }

            bool perfect = style == PopStyle.Perfect;
            pop.Label.text = RuntimeFontProvider.FormatForDisplay(text);
            pop.Label.color = perfect ? new Color(0.17f, 0.17f, 0.17f) : Color.white;
            pop.Back.color = perfect ? new Color(1f, 0.82f, 0.2f, 0.95f)
                : style == PopStyle.Penalty ? new Color(0.85f, 0.2f, 0.18f, 0.9f) : new Color(0f, 0f, 0f, 0.65f);
            pop.Rect.sizeDelta = perfect ? new Vector2(150f, 62f) : new Vector2(112f, 46f);
            pop.BaseAlpha = pop.Back.color.a;
            pop.Start = positionPx;
            pop.Duration = PopSeconds;
            pop.Remaining = PopSeconds;
            pop.Rect.anchoredPosition = positionPx;
            pop.Rect.SetAsLastSibling();
            pop.Rect.gameObject.SetActive(true);
        }

        private void UpdatePops(float deltaTime)
        {
            foreach (Pop pop in pops)
            {
                if (pop.Remaining <= 0f)
                {
                    continue;
                }

                pop.Remaining = Mathf.Max(0f, pop.Remaining - deltaTime);
                float t = 1f - pop.Remaining / pop.Duration;
                pop.Rect.anchoredPosition = pop.Start + new Vector2(0f, 12f + 52f * t);
                pop.Rect.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.6f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 1f, (t - 0.15f) / 0.85f));
                float alpha = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
                Color back = pop.Back.color;
                back.a = pop.BaseAlpha * alpha;
                pop.Back.color = back;
                Color text = pop.Label.color;
                text.a = alpha;
                pop.Label.color = text;
                if (pop.Remaining <= 0f)
                {
                    pop.Rect.gameObject.SetActive(false);
                }
            }
        }

        private static void DestroySafe(Object target)
        {
            // Edit-mode tests drive the module without a running player loop, where Destroy is not allowed.
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private static void Burst(ParticleSystem system, Vector3 position, int count)
        {
            if (system == null)
            {
                return;
            }

            system.transform.position = position;
            system.Emit(count);
        }
    }
}
