using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Multitask.Gameplay
{
    public sealed class ClickGaugeMinigameModule : MinigameModuleBase
    {
        private sealed class ConfettiState
        {
            public GameObject Instance;
            public RectTransform Rect;
            public Vector2 Velocity;
            public float Lifetime;
        }

        private readonly List<ConfettiState> confetti = new();
        private readonly ClickGaugeModel gauge = new();

        private RectTransform playArea;
        private RectTransform button;
        private MaskedFillBar gaugeBar;
        private TMP_Text status;
        private GameObject confettiTemplate;
        private GameAudioService audioService;
        private Key actionKey = Key.Numpad0;
        private float pulse;

        public float Gauge => gauge.Current;

        public void ConfigureView(
            RectTransform area,
            RectTransform buttonRect,
            MaskedFillBar fillBar,
            TMP_Text statusText,
            GameObject particlePrefab,
            Key inputKey,
            GameAudioService audio)
        {
            playArea = area;
            button = buttonRect;
            gaugeBar = fillBar;
            status = statusText;
            confettiTemplate = particlePrefab;
            actionKey = inputKey;
            audioService = audio;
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
            if (!IsRunning)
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
            if (button != null)
            {
                button.localScale = Vector3.one * Mathf.Lerp(1f, 0.82f, pulse);
            }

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

        private void SpawnConfetti()
        {
            if (confettiTemplate == null || Context.Pool == null || playArea == null || button == null)
            {
                return;
            }

            for (int index = 0; index < 5; index++)
            {
                GameObject instance = Context.Pool.Rent(confettiTemplate, playArea);
                RectTransform rect = instance.GetComponent<RectTransform>();
                rect.anchoredPosition = button.anchoredPosition;
                rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                Image graphic = instance.GetComponent<Image>();
                if (graphic != null)
                {
                    graphic.color = Color.HSVToRGB(Random.value, 0.62f, 1f);
                }
                confetti.Add(new ConfettiState
                {
                    Instance = instance,
                    Rect = rect,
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
                state.Rect.anchoredPosition += state.Velocity * deltaTime;
                state.Rect.Rotate(0f, 0f, 260f * deltaTime);
                if (state.Lifetime <= 0f)
                {
                    Context.Pool.Return(state.Instance);
                    confetti.RemoveAt(index);
                }
            }
        }

        private void ReturnAllConfetti()
        {
            for (int index = confetti.Count - 1; index >= 0; index--)
            {
                Context.Pool.Return(confetti[index].Instance);
            }
            confetti.Clear();
        }

        private void ResetView()
        {
            gauge.Reset();
            pulse = 0f;
            ReturnAllConfetti();
            if (button != null)
            {
                button.localScale = Vector3.one;
            }
            RefreshView();
        }

        private void RefreshView(bool depleted = false)
        {
            if (gaugeBar != null)
            {
                gaugeBar.SetNormalized(gauge.Normalized);
                gaugeBar.Color = Color.HSVToRGB(Mathf.Lerp(0f, 0.58f, gauge.Normalized), 0.72f, 1f);
            }
            if (status != null)
            {
                status.text = depleted ? "게이지 고갈!" : $"{Mathf.CeilToInt(gauge.Current)}%";
            }
        }
    }
}
