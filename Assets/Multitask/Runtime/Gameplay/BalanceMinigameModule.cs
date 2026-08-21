using Multitask.Audio;
using Multitask.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class BalanceMinigameModule : MinigameModuleBase
    {
        private readonly BalanceMotionModel motion = new();
        private RectTransform playArea;
        private RectTransform bar;
        private RectTransform ball;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private float hitCooldown;

        public float Angle => motion.Angle;

        public void ConfigureView(RectTransform area, RectTransform barRect, RectTransform ballRect, TMP_Text statusText,
            Key left, Key right, GameAudioService audio)
        {
            playArea = area;
            bar = barRect;
            ball = ballRect;
            status = statusText;
            leftKey = left;
            rightKey = right;
            audioService = audio;
        }

        private void Update()
        {
            if (!IsRunning || playArea == null) return;
            float input = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, input);
        }

        public void TickGame(float deltaTime, float input)
        {
            if (!IsRunning) return;
            hitCooldown = Mathf.Max(0f, hitCooldown - deltaTime);
            bool fell = motion.Step(deltaTime, input, playArea.rect);
            RefreshView();
            if (fell && hitCooldown <= 0f)
            {
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayAvoidObjectHit();
                hitCooldown = 0.65f;
                motion.Reset();
                RefreshView();
            }
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameReset() => ResetView();

        private void ResetView()
        {
            motion.Reset();
            hitCooldown = 0f;
            RefreshView();
        }

        private void RefreshView()
        {
            if (bar != null) bar.localRotation = Quaternion.Euler(0f, 0f, motion.Angle);
            if (ball != null)
            {
                ball.anchoredPosition = motion.BallPosition;
            }
            if (status != null)
            {
                status.text = $"균형 | {Mathf.RoundToInt(motion.Angle)}도";
            }
        }
    }
}
