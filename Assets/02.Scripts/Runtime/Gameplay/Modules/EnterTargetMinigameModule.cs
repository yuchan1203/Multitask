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
    public sealed class EnterTargetMinigameModule : MinigameModuleBase, IStageEffectsTicker
    {
        private const float CycleSeconds = 5f;
        private const int MissDamageMinInclusive = 14;
        private const int MissDamageMaxExclusive = 17;
        private const float LightsOutSeconds = 0.6f;
        private const float LightsOutAlpha = 0.72f;
        private const float CurtainWidthPx = 56f;
        private const float FootlightHeightPx = 22f;
        private const int FloorOrder = -50;
        private const int CurtainOrder = -20;
        private const int FootlightOrder = -19;
        private const int SparkleOrder = 4;
        private const int ConfettiOrder = 5;
        private const int LightsOutOrder = 10;
        private static readonly Color[] ConfettiColors =
        {
            new(1f, 0.38f, 0.38f), new(1f, 0.85f, 0.3f), new(0.4f, 0.85f, 1f), new(1f, 0.55f, 0.8f), new(0.6f, 0.95f, 0.45f)
        };

        /// <summary>A short-lived picture (sparkle, confetti): grows, drifts, falls, spins and fades out. Looks only; never collides.</summary>
        private sealed class FxState
        {
            public StageSprite Sprite;
            public float Age;
            public float Life;
            public float FromSize;
            public float ToSize;
            public float Alpha;
            public Vector2 Velocity;
            public float Gravity;
            public float Spin;
            public Color Tint;
        }

        private readonly System.Collections.Generic.List<FxState> effects = new();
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
        private StageSpritePool fxPool;
        private StageSprite floorSprite;
        private StageSprite curtainLeft;
        private StageSprite curtainRight;
        private StageSprite footlights;
        private StageSprite lightsOut;
        private Vector2 decorFittedFor;
        private float lightsOutTimer;
        private float effectClock;
        private bool flickerPlayed;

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

            fxPool = new StageSpritePool(stage.Player, stage.transform);
            CreateDecor();

            if (host.Area != null)
            {
                targetTimerText = UiFactory.CreateRuntimeText("TargetTimer", host.Area, "5.0", 30, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), stage.CountdownTextColor);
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
            TickEffects(Time.deltaTime);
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
                audioService?.PlayEnterApplause();
                SpawnSuccessEffects(stage.Target.Position);
                ShowFeedback(true);
                // Keep the 5s cadence: next spawn waits out the unused remainder of this cycle.
                HideTarget();
            }
            else if (cycleTimer <= 0f)
            {
                if (targetActive)
                {
                    Context.ApplyDamage(Random.Range(MissDamageMinInclusive, MissDamageMaxExclusive));
                    audioService?.PlayEnterLightsOut();
                    lightsOutTimer = LightsOutSeconds;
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
            flickerPlayed = false;
            if (IsRunning)
            {
                audioService?.PlayEnterSpotlightOn();
                SpawnFx(stage.SparkleSprite, stage.Target.Position, 14f, 58f, 0.5f, 0.95f, SparkleOrder, Vector2.zero, 0f, 0f, Color.white);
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
            ClearEffects();
            movement.Reset();
            entered = 0;
            feedbackTimer = 0f;
            feedbackSucceeded = false;
            if (stage != null) stage.Player.Position = Vector2.zero;
            PlaceTarget();
            RefreshTargetVisual();
            RefreshPlayerSprite();
        }

        private void SpawnSuccessEffects(Vector2 at)
        {
            SpawnFx(stage.SparkleSprite, at, 24f, 76f, 0.6f, 1f, SparkleOrder, Vector2.zero, 0f, 0f, Color.white);
            for (int index = 0; index < 16; index++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(60f, 170f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed + new Vector2(0f, 60f);
                SpawnFx(stage.ConfettiSprite, at, 9f, 9f, Random.Range(0.8f, 1.3f), 1f, ConfettiOrder, velocity, 240f,
                    Random.Range(-420f, 420f), ConfettiColors[Random.Range(0, ConfettiColors.Length)]);
            }
        }

        private void SpawnFx(Sprite art, Vector2 position, float fromSize, float toSize, float life, float alpha, int order,
            Vector2 velocity, float gravity, float spin, Color tint)
        {
            if (art == null || fxPool == null)
            {
                return;
            }

            StageSprite sprite = fxPool.Rent();
            sprite.name = "EnterFx";
            sprite.Renderer.sortingOrder = order;
            sprite.SetArt(art, Color.white);
            sprite.SizePx = new Vector2(fromSize, fromSize);
            sprite.Position = position;
            sprite.RotationZ = Random.Range(0f, 360f);
            sprite.Color = new Color(tint.r, tint.g, tint.b, alpha);
            effects.Add(new FxState
            {
                Sprite = sprite,
                Life = Mathf.Max(0.05f, life),
                FromSize = fromSize,
                ToSize = toSize,
                Alpha = alpha,
                Velocity = velocity,
                Gravity = gravity,
                Spin = spin,
                Tint = tint
            });
        }

        /// <summary>Everything that is only for looks: sparkles and confetti, the lights coming back after a miss, and the floor, curtains and footlights following the slot size.</summary>
        public void TickEffects(float deltaTime)
        {
            if (stage == null)
            {
                return;
            }

            effectClock += deltaTime;
            for (int index = effects.Count - 1; index >= 0; index--)
            {
                FxState fx = effects[index];
                fx.Age += deltaTime;
                float t = fx.Age / fx.Life;
                if (t >= 1f)
                {
                    effects.RemoveAt(index);
                    fxPool.Return(fx.Sprite);
                    continue;
                }

                float eased = 1f - (1f - t) * (1f - t);
                float size = Mathf.Lerp(fx.FromSize, fx.ToSize, eased);
                fx.Sprite.SizePx = new Vector2(size, size);
                fx.Velocity += new Vector2(0f, -fx.Gravity) * deltaTime;
                fx.Sprite.Position += fx.Velocity * deltaTime;
                fx.Sprite.RotationZ += fx.Spin * deltaTime;
                fx.Sprite.Color = new Color(fx.Tint.r, fx.Tint.g, fx.Tint.b, fx.Alpha * (1f - t) * (1f - t * 0.3f));
            }

            if (lightsOut != null)
            {
                lightsOutTimer = Mathf.Max(0f, lightsOutTimer - deltaTime);
                float fade = Mathf.Clamp01(lightsOutTimer / LightsOutSeconds);
                lightsOut.Color = new Color(0f, 0f, 0f, LightsOutAlpha * fade * fade);
            }

            if (footlights != null)
            {
                footlights.Color = new Color(1f, 1f, 1f, 0.9f + 0.1f * Mathf.Sin(effectClock * 2.4f));
            }

            TickDecor();
        }

        private void ClearEffects()
        {
            for (int index = effects.Count - 1; index >= 0; index--)
            {
                fxPool?.Return(effects[index].Sprite);
            }

            effects.Clear();
            lightsOutTimer = 0f;
            if (lightsOut != null)
            {
                lightsOut.Color = new Color(0f, 0f, 0f, 0f);
            }
        }

        /// <summary>The stage: planks over the whole slot, a curtain at each side, footlights along the front and the dark that falls on a miss.</summary>
        private void CreateDecor()
        {
            if (stage == null || fxPool == null || stage.FloorSprite == null)
            {
                return;
            }

            floorSprite = CreateDecorSprite("EnterFloor", stage.FloorSprite, FloorOrder);
            curtainLeft = CreateDecorSprite("EnterCurtain", stage.CurtainSprite, CurtainOrder);
            curtainRight = CreateDecorSprite("EnterCurtain", stage.CurtainSprite, CurtainOrder);
            footlights = CreateDecorSprite("EnterFootlights", stage.FootlightSprite, FootlightOrder);
            lightsOut = fxPool.Rent();
            lightsOut.name = "EnterLightsOut";
            lightsOut.Renderer.sortingOrder = LightsOutOrder;
            lightsOut.SetArt(null, new Color(0f, 0f, 0f, 0f));
        }

        private StageSprite CreateDecorSprite(string spriteName, Sprite art, int order)
        {
            if (art == null)
            {
                return null;
            }

            StageSprite layer = fxPool.Rent();
            layer.name = spriteName;
            layer.Renderer.sortingOrder = order;
            layer.SetArt(art, Color.white);
            layer.Stretch = true;
            return layer;
        }

        /// <summary>The size follows the slot, which may only be laid out after setup.</summary>
        private void TickDecor()
        {
            if (host == null || floorSprite == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            if (bounds.size.sqrMagnitude < 1f || bounds.size == decorFittedFor)
            {
                return;
            }

            decorFittedFor = bounds.size;
            floorSprite.SizePx = bounds.size * 1.1f;
            floorSprite.Position = Vector2.zero;
            if (lightsOut != null)
            {
                lightsOut.SizePx = bounds.size * 1.2f;
                lightsOut.Position = Vector2.zero;
            }

            if (curtainLeft != null && curtainRight != null)
            {
                Vector2 size = new(CurtainWidthPx, bounds.height + 20f);
                float x = bounds.width * 0.5f - CurtainWidthPx * 0.5f;
                curtainLeft.SizePx = size;
                curtainRight.SizePx = size;
                curtainLeft.Position = new Vector2(-x, 0f);
                curtainRight.Position = new Vector2(x, 0f);
                curtainRight.Scale = new Vector2(-1f, 1f);
            }

            if (footlights != null)
            {
                footlights.SizePx = new Vector2(bounds.width + 20f, FootlightHeightPx);
                footlights.Position = new Vector2(0f, bounds.yMin + FootlightHeightPx * 0.5f);
            }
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
            float cycleLength = CycleSeconds * SpawnIntervalScale;
            bool flickering = stage.FloorSprite != null && cycleTimer <= Mathf.Min(1.5f, cycleLength * 0.3f);
            if (flickering && !flickerPlayed)
            {
                flickerPlayed = true;
                audioService?.PlayEnterFlicker();
            }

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

            if (flickering)
            {
                // The bulb is about to die: the light stutters.
                float stutter = Mathf.PerlinNoise(Time.time * 18f, 0.37f);
                target.Color = new Color(1f, 1f, 1f, Mathf.Lerp(0.55f, 1f, stutter));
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
