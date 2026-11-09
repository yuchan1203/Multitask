using Multitask.Audio;
using Multitask.Minigames;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Enter target: walk into the glowing zone before its countdown runs out. The scene is a world stage
    /// (<see cref="EnterTargetStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels). The countdown number is a UI label laid over the zone.
    /// </summary>
    public sealed class EnterTargetMinigameModule : MinigameModuleBase
    {
        private const float CycleSeconds = 5f;
        private const int MissDamageMinInclusive = 14;
        private const int MissDamageMaxExclusive = 17;

        private readonly TwoAxisMovementModel movement = new();
        private WorldStageHost host;
        private EnterTargetStageLayout stage;
        private TMP_Text targetTimerText;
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

        public int EnteredCount => entered;
        public float TargetTimeRemaining => targetActive ? cycleTimer : 0f;
        public float CycleTimeRemaining => cycleTimer;
        public bool IsTargetActive => targetActive;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;
        public Vector2 TargetPositionPx => stage == null ? Vector2.zero : stage.Target.Position;

        public void ConfigureStage(WorldStageHost stageHost, EnterTargetStageLayout layout, Key left, Key right, Key down, Key up, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            if (host.Area != null)
            {
                targetTimerText = UiFactory.CreateRuntimeText("TargetTimer", host.Area, "5.0", 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Color.white);
                ((RectTransform)targetTimerText.transform).sizeDelta = stage.Target.SizePx * new Vector2(0.8f, 0.36f);
                targetTimerText.raycastTarget = false;
                targetTimerText.gameObject.SetActive(false);
            }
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
            if (!IsRunning || stage == null || host == null) return;
            stage.Player.Position = movement.Step(stage.Player.Position, input, deltaTime, host.BoundsPx, stage.Player.SizePx * 0.5f);
            cycleTimer -= deltaTime;
            feedbackTimer = Mathf.Max(0f, feedbackTimer - deltaTime);

            if (targetActive && StageSprite.Overlaps(stage.Player, stage.Target, 0.72f))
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
        }

        protected override void OnGameStarted() => ResetView();
        protected override void OnGameReset() => ResetView();

        protected override void OnGameStopped()
        {
            if (targetTimerText != null)
            {
                targetTimerText.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            // The label lives in the play area, which outlives the stage by a moment; remove it with the module.
            if (targetTimerText != null)
            {
                if (Application.isPlaying) Destroy(targetTimerText.gameObject);
                else DestroyImmediate(targetTimerText.gameObject);
            }
        }

        private void PlaceTarget()
        {
            if (stage == null || host == null) return;
            Rect bounds = host.BoundsPx;
            float halfX = Mathf.Max(stage.Target.SizePx.x * 0.5f, 8f);
            float halfY = Mathf.Max(stage.Target.SizePx.y * 0.5f, 8f);
            stage.Target.Position = new Vector2(
                Random.Range(bounds.xMin + halfX, bounds.xMax - halfX),
                Random.Range(bounds.yMin + halfY, bounds.yMax - halfY));
            stage.Target.gameObject.SetActive(true);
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
            if (stage != null)
            {
                stage.Target.gameObject.SetActive(false);
            }
        }

        private void ResetView()
        {
            movement.Reset();
            entered = 0;
            feedbackTimer = 0f;
            feedbackSucceeded = false;
            if (stage != null) stage.Player.Position = Vector2.zero;
            PlaceTarget();
            RefreshTargetVisual();
            RefreshPlayerSprite();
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
                if (targetActive)
                {
                    targetTimerText.text = $"{Mathf.Max(0f, cycleTimer):0.0}";
                    ((RectTransform)targetTimerText.transform).anchoredPosition = stage.Target.Position;
                }
            }

            if (stage == null || !targetActive)
            {
                return;
            }

            StageSprite target = stage.Target;
            Sprite[] targetSprites = stage.TargetSprites;
            float pulse = 0.86f + Mathf.Sin(Time.time * 6f) * 0.12f;
            target.Scale = Vector2.one * pulse;
            Color tint = Color.Lerp(new Color(1f, 0.4f, 0.6f), new Color(0.4f, 1f, 0.75f), Mathf.Clamp01(cycleTimer / (CycleSeconds * SpawnIntervalScale)));
            if (targetSprites.Length > 0)
            {
                int countdown = Mathf.Clamp(Mathf.CeilToInt(cycleTimer), 1, targetSprites.Length);
                target.SetArt(targetSprites[targetSprites.Length - countdown], Color.white);
            }
            else
            {
                target.Color = tint;
            }
        }

        private void RefreshPlayerSprite()
        {
            if (stage == null || stage.PlayerSprites.Length == 0)
            {
                return;
            }

            Sprite[] playerSprites = stage.PlayerSprites;
            int index = 0;
            if (feedbackTimer > 0f)
            {
                index = feedbackSucceeded
                    ? Mathf.Min(playerSprites.Length - 1, 2)
                    : Mathf.Min(playerSprites.Length - 1, 1);
            }

            stage.Player.SetArt(playerSprites[index], Color.white);
        }
    }
}
