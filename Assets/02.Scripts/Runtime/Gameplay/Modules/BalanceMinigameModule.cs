using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Balance: a ball rolls along a bar the player tilts with the left and right keys; letting it fall costs health.
    /// The scene is a world stage (<see cref="BalanceStageView"/>) rendered into the slot by a <see cref="WorldStageHost"/>;
    /// how much the bar and ball move is <see cref="BalanceStageView.MotionScale"/>. The ball, bar and effects follow
    /// the <see cref="BalanceMotionModel"/>; all positions are reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class BalanceMinigameModule : MinigameModuleBase
    {
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;
        private const float FallCooldownSeconds = 0.65f;
        private const float RespawnPopSeconds = 0.35f;
        private const float StableSecondsForSparkle = 2.5f;
        private const float DangerStart = 0.7f;
        private const float ShakeSeconds = 0.22f;
        private const float DustInterval = 0.05f;

        private readonly BalanceMotionModel motion = new();
        private WorldStageHost host;
        private BalanceStageView stage;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private float hitCooldown;
        private float previousAlong;
        private float rollSpin;
        private float respawnRemaining;
        private float stableTimer;
        private float shakeRemaining;
        private float dustTimer;
        private float respawnWait;
        private bool ballWaiting;

        public float Angle => motion.Angle;
        public float MotionScale => motion.MotionScale;
        public bool BallOnBar => motion.IsOnBar;
        /// <summary>False while the ball waits to appear (at the start and after a fall).</summary>
        public bool BallVisible => !ballWaiting;
        public Vector2 BallPositionPx => motion.BallPosition;

        public void ConfigureStage(WorldStageHost stageHost, BalanceStageView view, Key left, Key right, GameAudioService audio)
        {
            host = stageHost;
            stage = view;
            leftKey = left;
            rightKey = right;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            motion.MotionScale = stage.MotionScale;
            RefreshView(0f);
        }

        private void Update()
        {
            if (!HasGameplayInput || host == null) return;
            // Left key → positive Z (CCW) → left side down; right key → negative Z → right side down.
            float input = (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f);
            TickGame(Time.deltaTime, input);
        }

        public void TickGame(float deltaTime, float input)
        {
            if (!IsRunning || stage == null || host == null) return;
            // Read every tick so the inspector value can be tuned while the game runs.
            motion.MotionScale = stage.MotionScale;
            hitCooldown = Mathf.Max(0f, hitCooldown - deltaTime);

            if (ballWaiting)
            {
                // No ball yet: the bar still tilts, and the new ball appears after the delay.
                motion.Step(deltaTime, input, host.BoundsPx);
                respawnWait -= deltaTime;
                if (respawnWait <= 0f)
                {
                    SpawnBall();
                }

                RefreshView(deltaTime);
                return;
            }

            // Small steps so a ball dropping fast onto the bar cannot slip through it on a slow frame.
            bool fell = false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime / (1f / 60f)));
            float step = deltaTime / steps;
            for (int index = 0; index < steps && !fell; index++)
            {
                fell = motion.Step(step, input, host.BoundsPx);
            }

            RefreshView(deltaTime);
            if (fell && hitCooldown <= 0f)
            {
                // Oops: the fall sound plays now, the new ball comes a moment later.
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayBalanceFall();
                Burst(stage.FallBurst, BallWorldPosition(), 14);
                shakeRemaining = ShakeSeconds;
                hitCooldown = FallCooldownSeconds;
                motion.Reset();
                motion.AssignRandomIdleDriftIfFlat();
                BeginRespawnWait();
                RefreshView(0f);
            }
        }

        private void BeginRespawnWait()
        {
            ballWaiting = true;
            respawnWait = Mathf.Max(0f, stage.RespawnDelaySeconds);
            motion.BallActive = false;
            previousAlong = 0f;
            rollSpin = 0f;
            stableTimer = 0f;
            audioService?.SetBalanceRoll(0f);
            stage.BallRig.gameObject.SetActive(false);
        }

        /// <summary>The new ball pops in a little above the bar, at a fixed height and a slightly random spot, and drops onto it.</summary>
        private void SpawnBall()
        {
            ballWaiting = false;
            float x = Random.Range(-stage.SpawnXRangePx, stage.SpawnXRangePx);
            motion.SpawnAbove(new Vector2(x, stage.SpawnHeightPx));
            previousAlong = 0f;
            rollSpin = 0f;
            respawnRemaining = RespawnPopSeconds;
            stage.BallRig.gameObject.SetActive(true);
            RefreshView(0f);
            Burst(stage.RespawnPuff, BallWorldPosition(), 8);
            audioService?.PlayBalanceRespawn();
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameReset() => ResetView();

        protected override void OnGameStopped()
        {
            audioService?.SetBalanceRoll(0f);
        }

        private void OnDestroy()
        {
            audioService?.SetBalanceRoll(0f);
        }

        private void ResetView()
        {
            motion.MotionScale = stage != null ? stage.MotionScale : 1f;
            motion.Reset();
            motion.AssignRandomIdleDriftIfFlat();
            hitCooldown = 0f;
            previousAlong = 0f;
            rollSpin = 0f;
            respawnRemaining = 0f;
            stableTimer = 0f;
            shakeRemaining = 0f;
            audioService?.SetBalanceRoll(0f);
            if (stage != null)
            {
                // The first ball also waits a moment before it appears.
                BeginRespawnWait();
            }

            RefreshView(0f);
        }

        // ---- View and feel --------------------------------------------------------------------------------

        private Vector3 BallWorldPosition()
        {
            return stage.BallRig.position;
        }

        private void RefreshView(float deltaTime)
        {
            if (stage == null)
            {
                return;
            }

            float angle = motion.Angle;
            float along = motion.AlongBar;
            float edge01 = Mathf.Clamp01(Mathf.Abs(along) / BalanceMotionModel.BarHalfLength);
            float speed = deltaTime > 0f ? Mathf.Abs(along - previousAlong) / deltaTime : 0f;
            float speed01 = Mathf.Clamp01(speed / 260f);
            if (deltaTime > 0f && motion.IsOnBar)
            {
                // The ball spins as it rolls.
                rollSpin -= (along - previousAlong) / (stage.BallSizePx.x * 0.5f) * Mathf.Rad2Deg;
            }

            previousAlong = along;

            // The bar tilts and, near either end, blinks to warn that the ball is about to fall (the pictures are
            // already red, so the warning fades them instead of tinting them).
            stage.Bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            float danger = Mathf.Clamp01((edge01 - DangerStart) / (1f - DangerStart));
            float blink = Mathf.PingPong(Time.unscaledTime * 7f, 1f);
            float fade = 1f - 0.55f * danger * blink;
            stage.Bar.color = new Color(1f, 1f, 1f, fade);
            stage.Ball.color = new Color(1f, 1f, 1f, 1f - 0.3f * danger * blink);

            if (ballWaiting)
            {
                audioService?.SetBalanceRoll(0f);
                UpdateCameraShake(deltaTime);
                return;
            }

            // The ball sits on the bar, stretches along it with speed, and pops back after a fall.
            Transform rig = stage.BallRig;
            Vector2 position = motion.BallPosition;
            rig.localPosition = new Vector3(position.x * Px, position.y * Px, 0f);
            rig.localRotation = motion.IsOnBar ? Quaternion.Euler(0f, 0f, angle) : Quaternion.identity;
            float stretch = motion.IsOnBar ? speed01 : 0f;
            float pop = 1f;
            if (respawnRemaining > 0f)
            {
                respawnRemaining = Mathf.Max(0f, respawnRemaining - deltaTime);
                float t = 1f - respawnRemaining / RespawnPopSeconds;
                // A small overshoot makes the ball feel like it bounces into place.
                pop = Mathf.Clamp01(t) < 1f ? 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f) : 1f;
            }

            rig.localScale = new Vector3((1f + 0.18f * stretch) * pop, (1f - 0.12f * stretch) * pop, 1f);
            stage.Ball.transform.localRotation = Quaternion.Euler(0f, 0f, rollSpin);

            UpdateEffects(deltaTime, speed01, angle, along);
            UpdateCameraShake(deltaTime);
        }

        private void UpdateEffects(float deltaTime, float speed01, float angle, float along)
        {
            // Rolling rumble: louder and higher with speed.
            audioService?.SetBalanceRoll(motion.IsOnBar && IsRunning ? speed01 : 0f);

            // Dust kicks up behind a fast ball.
            if (motion.IsOnBar && speed01 > 0.35f)
            {
                dustTimer -= deltaTime;
                if (dustTimer <= 0f)
                {
                    dustTimer = DustInterval;
                    Vector3 down = stage.BallRig.TransformDirection(Vector3.down) * (stage.BallSizePx.y * 0.5f * Px);
                    Burst(stage.RollDust, stage.BallRig.position + down, 1);
                }
            }

            // Keeping the ball calm in the middle for a while earns a sparkle.
            if (motion.IsOnBar && Mathf.Abs(along) < 40f && Mathf.Abs(angle) < 10f)
            {
                stableTimer += deltaTime;
                if (stableTimer >= StableSecondsForSparkle)
                {
                    stableTimer = 0f;
                    Burst(stage.StableSparkle, BallWorldPosition(), 6);
                    audioService?.PlayBalanceStable();
                }
            }
            else
            {
                stableTimer = 0f;
            }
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
                float strength = 7f * (shakeRemaining / ShakeSeconds) * Px;
                position += new Vector3(Random.Range(-1f, 1f) * strength, Random.Range(-1f, 1f) * strength, 0f);
            }

            stage.StageCamera.transform.localPosition = position;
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
