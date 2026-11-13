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
    /// Click gauge as a campfire: tap the action key to pump the bellows and keep a dying fire alight. The rules are the
    /// old gauge (<see cref="ClickGaugeModel"/>); this module only turns the gauge into a fire, light, darkness, embers,
    /// smoke and sound. The scene is a world stage (<see cref="ClickGaugeStageLayout"/>) rendered into the slot by a
    /// <see cref="WorldStageHost"/>; every position is in reference pixels (1 world unit = 100 pixels). The percentage is a
    /// UI label in the top right of the slot.
    /// </summary>
    public sealed class ClickGaugeMinigameModule : MinigameModuleBase
    {
        private const float ReferenceWidth = 400f;
        private const float ReferenceHeight = 300f;
        /// <summary>How long the fire stays out (smoke only) before the relight starts.</summary>
        private const float ExtinguishHoldSeconds = 0.15f;
        private const float BlazeRearmLevel = 0.7f;
        /// <summary>The colour of the night that closes in (darkness veil and vignette); the pictures' own colour is ignored.</summary>
        private static readonly Color NightVeil = new(0.02f, 0.03f, 0.08f);

        private enum ParticleKind
        {
            Ember,
            Smoke,
            Wind
        }

        private sealed class Particle
        {
            public ParticleKind Kind;
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public Vector2 StartSize;
            public Vector2 EndSize;
            public float StartAlpha;
        }

        private readonly List<Particle> particles = new();
        private readonly List<StageSprite> stars = new();
        private readonly List<Vector3> starAnchors = new();
        private readonly ClickGaugeModel gauge = new();

        private WorldStageHost host;
        private ClickGaugeStageLayout stage;
        private StageSpritePool emberPool;
        private StageSpritePool smokePool;
        private StageSpritePool windPool;
        private TMP_Text status;
        private GameAudioService audioService;
        private Key actionKey = Key.Numpad0;
        private float pulse;
        private float clock;
        private float relightTimer = -1f;
        private bool relightSoundPlayed;
        private bool blazeArmed;
        private float emberDebt;
        private float smokeDebt;
        private float outFlash;

        // Where the current frame put things, for spawning effects.
        private float scale = 1f;
        private Vector2 fireBase;
        private float fireHeight;
        private Vector2 nozzleTip;

        public float Gauge => gauge.Current;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        /// <summary>How big the fire is drawn, 0..1: the gauge, eased, and 0 while the fire is out after a depletion.</summary>
        public float FillNormalized { get; private set; } = 1f;
        public bool IsFireOut => relightTimer >= 0f;
        public bool IsInDanger => stage != null && !IsFireOut && FillNormalized < stage.DangerThreshold;
        public float DarknessAlpha => stage != null && stage.Darkness != null ? stage.Darkness.Color.a : 0f;
        public float FlameHeightPx => fireHeight;
        public int ActiveEmberCount => Count(ParticleKind.Ember);
        public int ActiveSmokeCount => Count(ParticleKind.Smoke);
        public int ActiveWindCount => Count(ParticleKind.Wind);

        public void ConfigureStage(WorldStageHost stageHost, ClickGaugeStageLayout layout, Key inputKey, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            actionKey = inputKey;
            audioService = audio;
            emberPool = stage.SpawnTemplate != null ? new StageSpritePool(stage.SpawnTemplate, stage.transform) : null;
            smokePool = stage.SmokeTemplate != null ? new StageSpritePool(stage.SmokeTemplate, stage.transform) : null;
            windPool = stage.WindTemplate != null ? new StageSpritePool(stage.WindTemplate, stage.transform) : null;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            // The darkness veil, glow and vignette lower the texture's alpha; show it opaque so the slot colour stays out.
            if (stage.DisplayMaterial != null)
            {
                host.SetDisplayMaterial(stage.DisplayMaterial);
            }

            if (host.Area != null)
            {
                status = UiFactory.CreateRuntimeText("GaugeStatus", host.Area, "100%", 22, new Vector2(0.6f, 0.8f), new Vector2(0.97f, 0.95f), Color.white);
                status.alignment = TextAlignmentOptions.MidlineRight;
                status.raycastTarget = false;
            }

            CreateStars();
            RefreshView(0f);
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

            clock += deltaTime;
            if (pressed)
            {
                pulse = 1f;
                SpawnEmbers(stage.EmberBurstCount, burst: true);
                SpawnWind();
                audioService?.PlayClickBellows(gauge.Normalized);
            }

            // Only the drain uses the scaled time; a press always adds the same amount.
            bool depleted = gauge.Step(deltaTime * ObjectSpeedScale, pressed);
            if (depleted)
            {
                Context.ApplyDamage(Random.Range(9, 12));
                audioService?.PlayClickExtinguish();
                // The model is full again at once; only the picture stays out for a moment and lights up again.
                relightTimer = 0f;
                relightSoundPlayed = false;
                blazeArmed = false;
                outFlash = 1f;
                SpawnSmoke(10, burst: true);
            }

            pulse = Mathf.MoveTowards(pulse, 0f, deltaTime * 7f);
            outFlash = Mathf.MoveTowards(outFlash, 0f, deltaTime * 2.5f);
            UpdateLevel(deltaTime, depleted);
            UpdateAmbient(deltaTime);
            UpdateParticles(deltaTime);
            RefreshView(deltaTime);
        }

        protected override void OnGameStarted()
        {
            ResetView();
        }

        protected override void OnGameStopped()
        {
            ReturnAllParticles();
            audioService?.SetClickFire(0f, 0f);
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void OnDestroy()
        {
            if (audioService != null)
            {
                audioService.SetClickFire(0f, 0f);
            }

            // The label lives in the play area, which outlives the stage by a moment; remove it with the module.
            if (status != null)
            {
                if (Application.isPlaying) Destroy(status.gameObject);
                else DestroyImmediate(status.gameObject);
            }
        }

        // ---- Level -----------------------------------------------------------------------------------------

        private void UpdateLevel(float deltaTime, bool wentOutThisFrame)
        {
            float target = gauge.Normalized;
            if (relightTimer >= 0f)
            {
                // A long frame must not skip the moment the fire is out.
                if (!wentOutThisFrame) relightTimer += deltaTime;
                float rising = (relightTimer - ExtinguishHoldSeconds) / Mathf.Max(0.01f, stage.RelightSeconds);
                if (rising >= 0f && !relightSoundPlayed)
                {
                    relightSoundPlayed = true;
                    audioService?.PlayClickRelight();
                    SpawnEmbers(stage.EmberBurstCount + 3, burst: true);
                }

                if (rising >= 1f)
                {
                    relightTimer = -1f;
                }
                else
                {
                    float eased = 1f - (1f - Mathf.Clamp01(rising)) * (1f - Mathf.Clamp01(rising));
                    FillNormalized = target * eased;
                    return;
                }
            }

            // Ease toward the gauge so a press swells the fire instead of snapping it.
            FillNormalized = Mathf.Lerp(FillNormalized, target, 1f - Mathf.Exp(-18f * deltaTime));
            if (FillNormalized >= stage.BlazeThreshold && blazeArmed)
            {
                blazeArmed = false;
                audioService?.PlayClickRoar();
            }
            else if (FillNormalized < BlazeRearmLevel)
            {
                blazeArmed = true;
            }
        }

        private float Danger01 => IsFireOut || FillNormalized >= stage.DangerThreshold
            ? 0f
            : 1f - FillNormalized / Mathf.Max(0.01f, stage.DangerThreshold);

        // ---- Particles -------------------------------------------------------------------------------------

        private void UpdateAmbient(float deltaTime)
        {
            float level = FillNormalized;
            if (IsFireOut)
            {
                emberDebt = smokeDebt = 0f;
                return;
            }

            // Big fires keep shedding embers; small ones smoke.
            emberDebt += deltaTime * Mathf.Max(0f, level - 0.45f) * 12f;
            smokeDebt += deltaTime * Mathf.Max(0f, 0.55f - level) * 8f;
            while (emberDebt >= 1f)
            {
                emberDebt -= 1f;
                SpawnEmbers(1, burst: false);
            }

            while (smokeDebt >= 1f)
            {
                smokeDebt -= 1f;
                SpawnSmoke(1, burst: false);
            }
        }

        private void SpawnEmbers(int count, bool burst)
        {
            if (emberPool == null)
            {
                return;
            }

            for (int index = 0; index < count; index++)
            {
                float size = Random.Range(4.5f, 8f) * scale * (burst ? 1f : 0.8f);
                Spawn(ParticleKind.Ember, emberPool,
                    fireBase + new Vector2(Random.Range(-18f, 18f) * scale, Mathf.Max(6f * scale, fireHeight * Random.Range(0.25f, 0.7f))),
                    new Vector2(Random.Range(-60f, 60f), Random.Range(burst ? 90f : 50f, burst ? 190f : 110f)) * scale,
                    Random.Range(0.6f, 1.1f), new Vector2(size, size), new Vector2(size, size) * 0.4f, 1f);
            }
        }

        private void SpawnSmoke(int count, bool burst)
        {
            if (smokePool == null)
            {
                return;
            }

            for (int index = 0; index < count; index++)
            {
                float start = Random.Range(burst ? 22f : 14f, burst ? 34f : 22f) * scale;
                Spawn(ParticleKind.Smoke, smokePool,
                    fireBase + new Vector2(Random.Range(-14f, 14f) * scale, Mathf.Max(8f * scale, fireHeight * 0.7f)),
                    new Vector2(Random.Range(-18f, 18f) * (burst ? 2f : 1f), Random.Range(28f, burst ? 80f : 48f)) * scale,
                    Random.Range(1.1f, 1.7f), new Vector2(start, start), new Vector2(start, start) * 2.4f, burst ? 0.7f : 0.45f);
            }
        }

        private void SpawnWind()
        {
            if (windPool == null)
            {
                return;
            }

            for (int index = 0; index < 2; index++)
            {
                Vector2 size = new Vector2(30f, 8f) * scale;
                Vector2 toFire = fireBase + new Vector2(-20f * scale, 10f * scale) - nozzleTip;
                Vector2 direction = toFire.sqrMagnitude > 0.01f ? toFire.normalized : Vector2.right;
                Spawn(ParticleKind.Wind, windPool,
                    nozzleTip + new Vector2(Random.Range(0f, 6f), Random.Range(-5f, 5f)) * scale,
                    direction * Random.Range(240f, 300f) * scale,
                    0.24f, size, size * 1.5f, 0.8f);
            }
        }

        private void Spawn(ParticleKind kind, StageSpritePool pool, Vector2 position, Vector2 velocity, float lifetime, Vector2 startSize,
            Vector2 endSize, float startAlpha)
        {
            StageSprite sprite = pool.Rent();
            sprite.Position = position;
            sprite.SizePx = startSize;
            sprite.RotationZ = kind == ParticleKind.Wind ? Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg : Random.Range(0f, 360f);
            particles.Add(new Particle
            {
                Kind = kind,
                Sprite = sprite,
                Velocity = velocity,
                Lifetime = lifetime,
                StartSize = startSize,
                EndSize = endSize,
                StartAlpha = startAlpha
            });
        }

        private void UpdateParticles(float deltaTime)
        {
            for (int index = particles.Count - 1; index >= 0; index--)
            {
                Particle particle = particles[index];
                particle.Age += deltaTime;
                float t = particle.Age / particle.Lifetime;
                if (t >= 1f)
                {
                    PoolFor(particle.Kind)?.Return(particle.Sprite);
                    particles.RemoveAt(index);
                    continue;
                }

                switch (particle.Kind)
                {
                case ParticleKind.Ember:
                    // Embers rise fast, slow down and drift; they cool from yellow to red as they fade.
                    particle.Velocity.y -= 70f * scale * deltaTime;
                    particle.Velocity.x += Mathf.Sin((clock + index) * 5f) * 40f * scale * deltaTime;
                    particle.Sprite.Color = WithAlpha(Color.Lerp(new Color(1f, 0.88f, 0.45f), new Color(1f, 0.28f, 0.06f), t),
                        particle.StartAlpha * (1f - t * t));
                    break;
                case ParticleKind.Smoke:
                    particle.Velocity.x *= 1f - deltaTime * 0.8f;
                    particle.Sprite.RotationZ += 25f * deltaTime;
                    particle.Sprite.Color = WithAlpha(new Color(0.5f, 0.52f, 0.6f), particle.StartAlpha * (1f - t));
                    break;
                default:
                    particle.Sprite.Color = WithAlpha(Color.white, particle.StartAlpha * (1f - t));
                    break;
                }

                particle.Sprite.Position += particle.Velocity * deltaTime;
                particle.Sprite.SizePx = Vector2.Lerp(particle.StartSize, particle.EndSize, t);
            }
        }

        private StageSpritePool PoolFor(ParticleKind kind)
        {
            return kind switch
            {
                ParticleKind.Ember => emberPool,
                ParticleKind.Smoke => smokePool,
                _ => windPool
            };
        }

        private int Count(ParticleKind kind)
        {
            int count = 0;
            foreach (Particle particle in particles)
            {
                if (particle.Kind == kind) count++;
            }

            return count;
        }

        private void ReturnAllParticles()
        {
            foreach (Particle particle in particles)
            {
                PoolFor(particle.Kind)?.Return(particle.Sprite);
            }

            particles.Clear();
        }

        // ---- View ------------------------------------------------------------------------------------------

        private void CreateStars()
        {
            if (stage.StarTemplate == null || stars.Count > 0)
            {
                return;
            }

            var pool = new StageSpritePool(stage.StarTemplate, stage.transform);
            for (int index = 0; index < stage.StarCount; index++)
            {
                stars.Add(pool.Rent());
                // x, y as fractions of the play area (upper half), z = twinkle phase.
                starAnchors.Add(new Vector3(Random.Range(0.03f, 0.97f), Random.Range(0.5f, 0.96f), Random.Range(0f, Mathf.PI * 2f)));
            }
        }

        private void ResetView()
        {
            gauge.Reset();
            pulse = 0f;
            outFlash = 0f;
            relightTimer = -1f;
            blazeArmed = false;
            emberDebt = smokeDebt = 0f;
            FillNormalized = gauge.Normalized;
            ReturnAllParticles();
            RefreshView(0f);
        }

        private void RefreshView(float deltaTime)
        {
            if (stage != null && host != null)
            {
                LayoutScene(host.BoundsPx, FillNormalized);
            }

            if (status != null)
            {
                status.text = IsFireOut ? "불이 꺼졌다!" : $"{Mathf.CeilToInt(gauge.Current)}%";
                status.color = IsFireOut ? new Color(1f, 0.55f, 0.45f) : Color.Lerp(new Color(1f, 0.55f, 0.4f), new Color(1f, 0.93f, 0.7f), FillNormalized);
            }

            if (IsRunning)
            {
                audioService?.SetClickFire(IsFireOut ? 0f : FillNormalized, Danger01);
            }
        }

        /// <summary>Places and colours the whole campfire for a fire of <paramref name="level"/> (0..1) in <paramref name="bounds"/>.</summary>
        private void LayoutScene(Rect bounds, float level)
        {
            scale = Mathf.Clamp(Mathf.Min(bounds.width / ReferenceWidth, bounds.height / ReferenceHeight), 0.5f, 3f);
            bool danger = IsInDanger;

            // Background: forest along the bottom (stretched to the width), stars that show more as the light fades.
            if (stage.Forest != null)
            {
                Sprite forest = stage.Forest.Renderer.sprite;
                float aspect = forest != null && stage.Forest.HasArt ? forest.rect.height / forest.rect.width : 0.275f;
                float height = Mathf.Clamp(bounds.width * aspect, bounds.height * 0.32f, bounds.height * 0.5f);
                stage.Forest.Stretch = true;
                stage.Forest.SizePx = new Vector2(bounds.width * 1.02f, height);
                stage.Forest.Position = new Vector2(bounds.center.x, bounds.yMin + height * 0.5f);
            }

            for (int index = 0; index < stars.Count; index++)
            {
                Vector3 anchor = starAnchors[index];
                float twinkle = 0.5f + 0.5f * Mathf.Sin(clock * (1.4f + index % 3 * 0.5f) + anchor.z);
                float size = (index % 4 == 0 ? 7f : 4.5f) * scale;
                stars[index].Position = new Vector2(bounds.xMin + bounds.width * anchor.x, bounds.yMin + bounds.height * anchor.y);
                stars[index].SizePx = new Vector2(size, size);
                stars[index].Color = WithAlpha(stars[index].Color, Mathf.Lerp(0.25f, 0.9f, twinkle) * Mathf.Lerp(1f, 0.45f, level));
            }

            // The campfire sits a little right of centre near the bottom, the bellows to its left.
            Vector2 hearth = new(bounds.center.x + 40f * scale, bounds.yMin + bounds.height * 0.2f + 6f * scale);
            fireBase = hearth + new Vector2(0f, 8f * scale);
            float flicker = Mathf.PerlinNoise(clock * 6f, 0.1f) - 0.5f;
            fireHeight = Mathf.Lerp(stage.FireMinHeightPx, stage.FireMaxHeightPx, level) * scale * (1f + 0.22f * pulse) * (1f + 0.16f * flicker);
            if (IsFireOut && FillNormalized <= 0.001f)
            {
                fireHeight = 0f;
            }

            float flameAlpha = danger ? Mathf.Lerp(0.55f, 1f, Mathf.PerlinNoise(clock * 14f, 0.7f)) : 1f;
            Color outer = Color.Lerp(new Color(0.62f, 0.1f, 0.05f), new Color(1f, 0.42f, 0.1f), level);
            Color middle = Color.Lerp(new Color(0.88f, 0.26f, 0.05f), new Color(1f, 0.68f, 0.16f), level);
            Color inner = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.93f, 0.55f), level);
            if (level >= stage.BlazeThreshold)
            {
                inner = Color.Lerp(inner, new Color(1f, 1f, 0.94f), (level - stage.BlazeThreshold) / Mathf.Max(0.01f, 1f - stage.BlazeThreshold));
            }

            inner = Color.Lerp(inner, Color.white, 0.3f * pulse);
            PlaceFlame(stage.FlameOuter, fireHeight, 0f, WithAlpha(outer, flameAlpha * 0.95f), 0.3f);
            PlaceFlame(stage.FlameMiddle, fireHeight * 0.72f, 2f * scale, WithAlpha(middle, flameAlpha), 1.7f);
            PlaceFlame(stage.FlameInner, fireHeight * 0.46f, 3f * scale, WithAlpha(inner, flameAlpha), 3.1f);

            // Light: a warm pool around the fire over a dark veil that thickens as the fire dies.
            float light = Mathf.Clamp01(level + 0.12f * pulse);
            if (stage.Glow != null)
            {
                float diameter = Mathf.Lerp(150f, 540f, level) * scale * (1f + 0.08f * pulse + 0.05f * flicker);
                stage.Glow.SizePx = new Vector2(diameter, diameter);
                stage.Glow.Position = fireBase + new Vector2(0f, 36f * scale);
                stage.Glow.Color = new Color(1f, Mathf.Lerp(0.45f, 0.62f, level), 0.22f, Mathf.Lerp(0.1f, 0.5f, level) + 0.15f * pulse);
            }

            Vector2 cover = bounds.size * 1.04f;
            if (stage.Darkness != null)
            {
                stage.Darkness.SizePx = cover;
                stage.Darkness.Position = bounds.center;
                float darkness = stage.DarknessMaxAlpha * Mathf.Pow(1f - light, 1.2f);
                stage.Darkness.Color = WithAlpha(NightVeil, Mathf.Clamp01(darkness + 0.25f * outFlash));
            }

            if (stage.Vignette != null)
            {
                stage.Vignette.SizePx = cover;
                stage.Vignette.Position = bounds.center;
                float beat = danger ? (0.5f + 0.5f * Mathf.Sin(clock * Mathf.PI * 2f * 2.2f)) * Danger01 : 0f;
                stage.Vignette.Color = WithAlpha(NightVeil, Mathf.Clamp01(Mathf.Lerp(0f, 0.45f, 1f - level) + 0.4f * beat + 0.5f * outFlash));
            }

            // Hearth and bellows are lit by the fire.
            Color lit = Color.Lerp(new Color(0.24f, 0.26f, 0.4f), new Color(1f, 0.93f, 0.84f), Mathf.Lerp(0.4f, 1f, light));
            if (stage.Hearth != null)
            {
                stage.Hearth.SizePx = new Vector2(170f, 68f) * scale;
                stage.Hearth.Position = hearth;
                if (stage.Hearth.HasArt) stage.Hearth.Color = lit;
            }

            if (stage.Bellows != null)
            {
                Vector2 bellowsSize = new Vector2(110f, 62f) * scale;
                stage.Bellows.SizePx = bellowsSize;
                stage.Bellows.Scale = new Vector2(1f + 0.06f * pulse, 1f - 0.22f * pulse);
                stage.Bellows.Position = new Vector2(hearth.x - 128f * scale, fireBase.y + 14f * scale);
                if (stage.Bellows.HasArt) stage.Bellows.Color = Color.Lerp(lit, Color.white, 0.15f);
                nozzleTip = stage.Bellows.Position + new Vector2(bellowsSize.x * 0.5f, 0f);
            }
            else
            {
                nozzleTip = fireBase + new Vector2(-90f * scale, 14f * scale);
            }
        }

        /// <summary>One flame layer standing on the fire base, swaying on its own noise.</summary>
        private void PlaceFlame(StageSprite flame, float height, float rise, Color color, float seed)
        {
            if (flame == null)
            {
                return;
            }

            float sway = Mathf.PerlinNoise(clock * 4.5f, seed) - 0.5f;
            float stretch = Mathf.PerlinNoise(seed, clock * 7f) - 0.5f;
            float visible = Mathf.Max(0.01f, height);
            flame.SizePx = new Vector2(visible * 0.6f * (1f + 0.12f * stretch), visible);
            flame.Stretch = true;
            flame.RotationZ = sway * 8f;
            flame.Position = fireBase + new Vector2(sway * 4f * scale, rise + visible * 0.5f);
            flame.Color = height <= 0.01f ? WithAlpha(color, 0f) : color;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }
    }
}
