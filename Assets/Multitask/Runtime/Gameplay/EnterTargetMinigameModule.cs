using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class EnterTargetMinigameModule : MinigameModuleBase
    {
        private readonly TwoAxisMovementModel movement = new();
        private RectTransform playArea;
        private RectTransform player;
        private RectTransform target;
        private Image targetImage;
        private Text status;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private Key downKey;
        private Key upKey;
        private float targetTimer;
        private int entered;

        public int EnteredCount => entered;
        public float TargetTimeRemaining => targetTimer;

        public void ConfigureView(RectTransform area, RectTransform playerRect, RectTransform targetRect,
            Image targetGraphic, Text statusText, Key left, Key right, Key down, Key up, GameAudioService audio)
        {
            playArea = area;
            player = playerRect;
            target = targetRect;
            targetImage = targetGraphic;
            status = statusText;
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
        }

        private void Update()
        {
            if (!IsRunning) return;
            Vector2 input = new(
                (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f),
                (Context.Input.IsKeyHeld(upKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(downKey) ? 1f : 0f));
            TickGame(Time.deltaTime, input);
        }

        public void TickGame(float deltaTime, Vector2 input)
        {
            if (!IsRunning || playArea == null || player == null || target == null) return;
            player.anchoredPosition = movement.Step(player.anchoredPosition, input, deltaTime, playArea.rect, player.rect.size * 0.5f);
            targetTimer -= deltaTime;
            if (UiCollision.Overlaps(player, target, 0.72f))
            {
                entered++;
                audioService?.PlayTargetObjectHit();
                PlaceTarget();
            }
            else if (targetTimer <= 0f)
            {
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayTargetObjectPlayerHit();
                PlaceTarget();
            }
            if (targetImage != null)
            {
                float pulse = 0.86f + Mathf.Sin(Time.time * 6f) * 0.12f;
                targetImage.color = Color.Lerp(new Color(1f, 0.4f, 0.6f), new Color(0.4f, 1f, 0.75f), Mathf.Clamp01(targetTimer / 5f));
                target.localScale = Vector3.one * pulse;
            }
            if (status != null) status.text = $"진입 {entered} · {Mathf.Max(0f, targetTimer):0.0}s";
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameReset() => ResetView();

        private void PlaceTarget()
        {
            if (playArea == null || target == null) return;
            Rect bounds = playArea.rect;
            target.anchoredPosition = new Vector2(Random.Range(bounds.xMin + 65f, bounds.xMax - 65f),
                Random.Range(bounds.yMin + 55f, bounds.yMax - 55f));
            targetTimer = 5f;
            if (IsRunning)
            {
                audioService?.PlayTargetObjectSpawn();
            }
        }

        private void ResetView()
        {
            movement.Reset();
            entered = 0;
            if (player != null) player.anchoredPosition = Vector2.zero;
            PlaceTarget();
            if (status != null) status.text = "빛나는 목표 안으로";
        }
    }
}
