using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Click gauge: tap the action key to keep a draining gauge from running out. The scene is a world stage
    /// (<see cref="ClickGaugeStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels). The percentage is a UI label above the gauge.
    /// </summary>
    public sealed class ClickGaugeMinigameModule : MinigameModuleBase
    {
        // The gauge track and its fill, as fractions of the play area / of the track (the UI layout it replaces).
        private static readonly Vector2 TrackMin = new(0.05f, 0.07f);
        private static readonly Vector2 TrackMax = new(0.95f, 0.22f);
        private static readonly Vector2 FillMin = new(0.02f, 0.18f);
        private static readonly Vector2 FillMax = new(0.98f, 0.82f);
        private static readonly Vector2 ButtonHome = new(0f, 48f);

        private sealed class ConfettiState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float Lifetime;
        }

        private readonly List<ConfettiState> confetti = new();
        private readonly ClickGaugeModel gauge = new();

        private WorldStageHost host;
        private ClickGaugeStageLayout stage;
        private StageSpritePool confettiPool;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key actionKey = Key.Numpad0;
        private float pulse;

        public float Gauge => gauge.Current;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        /// <summary>How full the gauge picture is, 0..1.</summary>
        public float FillNormalized { get; private set; }

        public void ConfigureStage(WorldStageHost stageHost, ClickGaugeStageLayout layout, Key inputKey, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            confettiPool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            actionKey = inputKey;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            if (host.Area != null)
            {
                status = UiFactory.CreateRuntimeText("GaugeStatus", host.Area, "100%", 22, new Vector2(0.2f, 0.23f), new Vector2(0.8f, 0.34f), Color.white);
                status.raycastTarget = false;
            }

            stage.Button.Position = ButtonHome;
            RefreshView();
        }

        private void Update()
        {
            if (!HasGameplayInput)
            {
                return;
            }

            TickGame(Time.deltaTime, Context.Input.WasKeyPressedThisFrame(actionKey));
        }

        public void TickGame(float deltaTime, bool pressed)
        {
            if (!IsRunning || stage == null)
            {
                return;
            }

            if (pressed)
            {
                pulse = 1f;
                SpawnConfetti();
                audioService?.PlayClick(gauge.Normalized);
            }

            // Only the drain uses the scaled time; a press always adds the same amount.
            bool depleted = gauge.Step(deltaTime * ObjectSpeedScale, pressed);
            if (depleted)
            {
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayTargetObjectPlayerHit();
            }

            pulse = Mathf.MoveTowards(pulse, 0f, deltaTime * 7f);
            stage.Button.Scale = Vector2.one * Mathf.Lerp(1f, 0.82f, pulse);

            UpdateConfetti(deltaTime);
            RefreshView(depleted);
        }

        protected override void OnGameStarted()
        {
            ResetView();
        }

        protected override void OnGameStopped()
        {
            ReturnAllConfetti();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void OnDestroy()
        {
            // The label lives in the play area, which outlives the stage by a moment; remove it with the module.
            if (status != null)
            {
                if (Application.isPlaying) Destroy(status.gameObject);
                else DestroyImmediate(status.gameObject);
            }
        }

        private void SpawnConfetti()
        {
            if (stage == null || confettiPool == null)
            {
                return;
            }

            for (int index = 0; index < 5; index++)
            {
                StageSprite sprite = confettiPool.Rent();
                sprite.Position = stage.Button.Position;
                sprite.RotationZ = Random.Range(0f, 360f);
                sprite.Color = Color.HSVToRGB(Random.value, 0.62f, 1f);
                confetti.Add(new ConfettiState
                {
                    Sprite = sprite,
                    Velocity = new Vector2(Random.Range(-180f, 180f), Random.Range(100f, 260f)),
                    Lifetime = 0.7f
                });
            }
        }

        private void UpdateConfetti(float deltaTime)
        {
            for (int index = confetti.Count - 1; index >= 0; index--)
            {
                ConfettiState state = confetti[index];
                state.Lifetime -= deltaTime;
                state.Velocity += Vector2.down * (500f * deltaTime);
                state.Sprite.Position += state.Velocity * deltaTime;
                state.Sprite.RotationZ += 260f * deltaTime;
                if (state.Lifetime <= 0f)
                {
                    confettiPool.Return(state.Sprite);
                    confetti.RemoveAt(index);
                }
            }
        }

        private void ReturnAllConfetti()
        {
            for (int index = confetti.Count - 1; index >= 0; index--)
            {
                confettiPool.Return(confetti[index].Sprite);
            }

            confetti.Clear();
        }

        private void ResetView()
        {
            gauge.Reset();
            pulse = 0f;
            ReturnAllConfetti();
            if (stage != null)
            {
                stage.Button.Scale = Vector2.one;
            }

            RefreshView();
        }

        private void RefreshView(bool depleted = false)
        {
            if (stage != null && host != null)
            {
                LayoutGauge(host.BoundsPx, gauge.Normalized);
            }

            if (status != null)
            {
                status.text = depleted ? "게이지 고갈!" : $"{Mathf.CeilToInt(gauge.Current)}%";
            }
        }

        /// <summary>The track hugs the bottom of the play area; the fill grows from its left end.</summary>
        private void LayoutGauge(Rect bounds, float normalized)
        {
            FillNormalized = normalized;
            Vector2 trackMin = new(bounds.xMin + bounds.width * TrackMin.x, bounds.yMin + bounds.height * TrackMin.y);
            Vector2 trackMax = new(bounds.xMin + bounds.width * TrackMax.x, bounds.yMin + bounds.height * TrackMax.y);
            Vector2 trackSize = trackMax - trackMin;
            stage.GaugeBack.SizePx = trackSize;
            stage.GaugeBack.Position = (trackMin + trackMax) * 0.5f;

            Vector2 fillMin = trackMin + Vector2.Scale(trackSize, FillMin);
            Vector2 fillMax = trackMin + Vector2.Scale(trackSize, FillMax);
            float fullWidth = fillMax.x - fillMin.x;
            float width = Mathf.Max(0.01f, fullWidth * Mathf.Clamp01(normalized));
            stage.GaugeFill.SizePx = new Vector2(width, fillMax.y - fillMin.y);
            stage.GaugeFill.Position = new Vector2(fillMin.x + width * 0.5f, (fillMin.y + fillMax.y) * 0.5f);
            stage.GaugeFill.Color = Color.HSVToRGB(Mathf.Lerp(0f, 0.58f, normalized), 0.72f, 1f);
        }
    }
}
