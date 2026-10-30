using Multitask.Audio;
using Multitask.Minigames;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class EnterTargetMinigameModule : MinigameModuleBase
    {
        private const float CycleSeconds = 5f;
        private const int MissDamageMinInclusive = 14;
        private const int MissDamageMaxExclusive = 17;

        private readonly TwoAxisMovementModel movement = new();
        private RectTransform playArea;
        private RectTransform player;
        private Image playerImage;
        private RectTransform target;
        private Image targetImage;
        private TMP_Text targetTimerText;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private Key downKey;
        private Key upKey;
        private float cycleTimer;
        private bool targetActive;
        private float feedbackTimer;
        private bool feedbackSucceeded;
        private int entered;
        private Sprite[] playerSprites = System.Array.Empty<Sprite>();
        private Sprite[] targetSprites = System.Array.Empty<Sprite>();

        public int EnteredCount => entered;
        public float TargetTimeRemaining => targetActive ? cycleTimer : 0f;
        public float CycleTimeRemaining => cycleTimer;
        public bool IsTargetActive => targetActive;

        public void ConfigureView(RectTransform area, RectTransform playerRect, RectTransform targetRect,
            Image targetGraphic, TMP_Text statusText, Key left, Key right, Key down, Key up, GameAudioService audio,
            Image playerGraphic = null, Sprite[] playerStateSprites = null, Sprite[] countdownSprites = null,
            TMP_Text targetCountdownText = null)
        {
            playArea = area;
            player = playerRect;
            playerImage = playerGraphic;
            target = targetRect;
            targetImage = targetGraphic;
            targetTimerText = targetCountdownText;
            status = statusText;
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
            playerSprites = playerStateSprites == null ? System.Array.Empty<Sprite>() : (Sprite[])playerStateSprites.Clone();
            targetSprites = countdownSprites == null ? System.Array.Empty<Sprite>() : (Sprite[])countdownSprites.Clone();
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            Vector2 input = new(
                (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f),
                (Context.Input.IsKeyHeld(upKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(downKey) ? 1f : 0f));
            TickGame(Time.deltaTime, input);
        }

        public void TickGame(float deltaTime, Vector2 input)
        {
            if (!IsRunning || playArea == null || player == null || target == null) return;
            player.anchoredPosition = movement.Step(player.anchoredPosition, input, deltaTime, playArea.rect, player.rect.size * 0.5f);
            cycleTimer -= deltaTime;
            feedbackTimer = Mathf.Max(0f, feedbackTimer - deltaTime);

            if (targetActive && UiCollision.Overlaps(player, target, 0.72f))
            {
                entered++;
                audioService?.PlayTargetObjectHit();
                ShowFeedback(true);
                // Keep the 5s cadence: next spawn waits out the unused remainder of this cycle.
                HideTarget();
            }
            else if (cycleTimer <= 0f)
            {
                if (targetActive)
                {
                    Context.ApplyDamage(Random.Range(MissDamageMinInclusive, MissDamageMaxExclusive));
                    audioService?.PlayTargetObjectPlayerHit();
                    ShowFeedback(false);
                }

                PlaceTarget();
            }

            RefreshTargetVisual();
            RefreshPlayerSprite();
            if (status != null)
            {
                status.text = targetActive
                    ? $"진입 {entered} | {Mathf.Max(0f, cycleTimer):0.0}s"
                    : $"진입 {entered} | 대기 {Mathf.Max(0f, cycleTimer):0.0}s";
            }
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameReset() => ResetView();

        private void PlaceTarget()
        {
            if (playArea == null || target == null) return;
            Rect bounds = playArea.rect;
            float halfX = Mathf.Max(target.rect.width * 0.5f, 8f);
            float halfY = Mathf.Max(target.rect.height * 0.5f, 8f);
            target.anchoredPosition = new Vector2(
                Random.Range(bounds.xMin + halfX, bounds.xMax - halfX),
                Random.Range(bounds.yMin + halfY, bounds.yMax - halfY));
            target.gameObject.SetActive(true);
            targetActive = true;
            cycleTimer = CycleSeconds * SpawnIntervalScale;
            if (IsRunning)
            {
                audioService?.PlayTargetObjectSpawn();
            }
        }

        private void HideTarget()
        {
            targetActive = false;
            if (target != null)
            {
                target.gameObject.SetActive(false);
            }
        }

        private void ResetView()
        {
            movement.Reset();
            entered = 0;
            feedbackTimer = 0f;
            feedbackSucceeded = false;
            if (player != null) player.anchoredPosition = Vector2.zero;
            PlaceTarget();
            RefreshPlayerSprite();
            if (status != null) status.text = "빛나는 목표 안으로";
        }

        private void ShowFeedback(bool succeeded)
        {
            feedbackSucceeded = succeeded;
            feedbackTimer = 0.34f;
        }

        private void RefreshTargetVisual()
        {
            if (targetTimerText != null)
            {
                targetTimerText.gameObject.SetActive(targetActive);
                targetTimerText.text = targetActive
                    ? $"{Mathf.Max(0f, cycleTimer):0.0}"
                    : string.Empty;
            }

            if (targetImage == null || !targetActive)
            {
                return;
            }

            float pulse = 0.86f + Mathf.Sin(Time.time * 6f) * 0.12f;
            targetImage.color = Color.Lerp(new Color(1f, 0.4f, 0.6f), new Color(0.4f, 1f, 0.75f), Mathf.Clamp01(cycleTimer / (CycleSeconds * SpawnIntervalScale)));
            target.localScale = Vector3.one * pulse;
            if (targetSprites.Length > 0)
            {
                int countdown = Mathf.Clamp(Mathf.CeilToInt(cycleTimer), 1, targetSprites.Length);
                targetImage.sprite = targetSprites[targetSprites.Length - countdown];
                targetImage.color = Color.white;
                targetImage.preserveAspect = true;
            }
        }

        private void RefreshPlayerSprite()
        {
            if (playerImage == null || playerSprites.Length == 0)
            {
                return;
            }

            int index = 0;
            if (feedbackTimer > 0f)
            {
                index = feedbackSucceeded
                    ? Mathf.Min(playerSprites.Length - 1, 2)
                    : Mathf.Min(playerSprites.Length - 1, 1);
            }
            playerImage.sprite = playerSprites[index];
            playerImage.color = Color.white;
            playerImage.preserveAspect = playerImage.sprite != null;
        }
    }
}
