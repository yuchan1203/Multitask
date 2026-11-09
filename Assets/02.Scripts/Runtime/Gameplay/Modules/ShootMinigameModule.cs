using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Shoot: a turret slides along the defence line and fires by itself; the player aims it so the shots break the
    /// meteors before they reach the line. The scene is a world stage (<see cref="ShootStageView"/>) rendered into the
    /// slot by a <see cref="WorldStageHost"/>; every position is in reference pixels (1 world unit = 100 pixels).
    /// The defence line is the bottom edge for the left/right variants and the right edge for the up/down ones.
    /// </summary>
    public sealed class ShootMinigameModule : MinigameModuleBase
    {
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;
        private const float PlayerInputGain = 2f;
        private const float BeamFireInterval = 0.4f;
        private const float BeamSpawnOffset = 36f;
        private const float TravelSpeedScale = 1.5f;
        private const float BeamSpeed = 360f * TravelSpeedScale;
        private const float MeteorSpeed = 60f * TravelSpeedScale;
        private const float MeteorTelegraphSeconds = 0.72f;
        private const float MeteorSpawnOffset = 12f;
        private const float PlayerEdgeInset = 0.5f;
        private const float PlayerMoveHalfExtent = 0.5f;
        private const float EdgeSafetyPadding = 4f;
        /// <summary>Beam/player costume points up; +90° Z aims left, -90° aims right.</summary>
        private const float BeamUpZDegrees = 0f;
        private const float BeamLeftZDegrees = 90f;
        /// <summary>WS meteors travel left→right; sprite faces travel at +90° Z.</summary>
        private const float MeteorVerticalZDegrees = BeamLeftZDegrees;
        private const float PlayerVerticalZDegrees = 90f;
        private static readonly Color PlayerFallback = new(0.35f, 0.9f, 1f);

        // Game feel.
        private const float ComboWindowSeconds = 2.5f;
        private const float DeploySeconds = 0.3f;
        private const float RecoilSeconds = 0.1f;
        private const float TrailInterval = 0.03f;
        private const float DamagedSmokeSeconds = 1.2f;
        private const float GuideThicknessPx = 4f;
        private const float DamageFlashSeconds = 0.22f;
        private const float ShieldFlashSeconds = 0.35f;
        private const float FarStarSpeedPx = 14f;
        private const float NearStarSpeedPx = 42f;
        private const float FarStarsPerSecond = 5f;
        private const float NearStarsPerSecond = 3f;
        private static readonly Color GuideColor = new(1f, 0.25f, 0.3f);
        private static readonly Color ShieldColor = new(0.3f, 0.89f, 1f);

        private sealed class MovingObject
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public Sprite ActiveSprite;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
            public float ActiveRotationZ;
            public float TelegraphRemaining;
            public StageSprite Guide;
            public float TrailTimer;
            public bool IsBig;
        }

        private readonly List<MovingObject> shots = new();
        private readonly List<MovingObject> targets = new();
        private readonly DodgeMovementModel movement = new();
        private readonly StageCameraShake shake = new();
        private WorldStageHost host;
        private ShootStageView stage;
        private StageSpritePool shotPool;
        private StageSpritePool targetPool;
        private StageSpritePool guidePool;
        private GameAudioService audioService;
        private Key leftKey;
        private Key rightKey;
        private bool verticalControl;
        private Sprite normalPlayerSprite;
        private Rect laidOutBounds;
        private float shotTimer;
        private float targetTimer;
        private float damageFlash;
        private int destroyedTargets;

        private float hitStopRemaining;
        private float recoilRemaining;
        private float deployRemaining;
        private float shieldFlash;
        private float damagedSmokeRemaining;
        private float smokeTimer;
        private float comboTimer;
        private float lean;
        private float farStarTimer;
        private float nearStarTimer;
        private int combo;

        public int DestroyedTargets => destroyedTargets;
        public int ActiveShotCount => shots.Count;
        public int ActiveTargetCount => targets.Count;
        public bool UsesVerticalPlayAxis => verticalControl;
        public Vector2 PlayerPosition => stage == null ? Vector2.zero : stage.Player.Position;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        /// <summary>Meteors broken in a row without a hit; the break sound climbs with it.</summary>
        public int Combo => combo;
        public bool IsHitStopActive => hitStopRemaining > 0f;
        public float CameraShakeStrengthPx => shake.CurrentStrengthPx;

        public void ConfigureStage(WorldStageHost stageHost, ShootStageView view, Key negative, Key positive, bool vertical,
            GameAudioService audio)
        {
            host = stageHost;
            stage = view;
            shotPool = new StageSpritePool(stage.ShotTemplate, stage.transform);
            targetPool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            guidePool = stage.GuideTemplate != null ? new StageSpritePool(stage.GuideTemplate, stage.transform) : null;
            leftKey = negative;
            rightKey = positive;
            verticalControl = vertical;
            audioService = audio;
            normalPlayerSprite = stage.Player.Art;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            ApplyPlayerOrientation();
        }

        /// <summary>Where the active meteors are and how they move, for bots and tests.</summary>
        public void CopyTargets(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (MovingObject target in targets)
            {
                into.Add(new StageObjectSnapshot(target.Sprite.Position, target.Velocity));
            }
        }

        /// <summary>Where the active shots are, for tests.</summary>
        public void CopyShots(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (MovingObject shot in shots)
            {
                into.Add(new StageObjectSnapshot(shot.Sprite.Position, shot.Velocity));
            }
        }

        private void Update()
        {
            if (!HasGameplayInput) return;
            float axis = (Context.Input.IsKeyHeld(rightKey) ? 1f : 0f) - (Context.Input.IsKeyHeld(leftKey) ? 1f : 0f);
            TickGame(Time.deltaTime, axis);
        }

        public void TickGame(float deltaTime, float horizontalInput)
        {
            if (!IsRunning || stage == null || host == null) return;
            Rect bounds = host.BoundsPx;
            EnsureLayout(bounds);

            // A tiny freeze when a meteor breaks. Only for frame-sized steps, so a big test step still plays out.
            if (hitStopRemaining > 0f)
            {
                if (deltaTime < 0.1f)
                {
                    hitStopRemaining -= deltaTime;
                    UpdateVisuals(deltaTime, horizontalInput);
                    return;
                }

                hitStopRemaining = 0f;
            }

            StageSprite player = stage.Player;
            Vector2 size = player.SizePx;
            Vector2 position = player.Position;
            float lower = verticalControl
                ? bounds.yMin + size.y * PlayerMoveHalfExtent + EdgeSafetyPadding
                : bounds.xMin + size.x * PlayerMoveHalfExtent + EdgeSafetyPadding;
            float upper = verticalControl
                ? bounds.yMax - size.y * PlayerMoveHalfExtent - EdgeSafetyPadding
                : bounds.xMax - size.x * PlayerMoveHalfExtent - EdgeSafetyPadding;
            float value = movement.Step(verticalControl ? position.y : position.x, horizontalInput, deltaTime, lower, upper, PlayerInputGain);
            if (verticalControl)
            {
                position.x = bounds.xMax - size.x * PlayerEdgeInset - EdgeSafetyPadding;
                position.y = value;
            }
            else
            {
                position.x = value;
                position.y = bounds.yMin + size.y * PlayerEdgeInset + EdgeSafetyPadding;
            }

            player.Position = position;
            ApplyPlayerOrientation();

            shotTimer -= deltaTime;
            targetTimer -= deltaTime;
            if (shotTimer <= 0f)
            {
                FireShot(player.Position);
                shotTimer = BeamFireInterval;
            }

            if (targetTimer <= 0f)
            {
                Vector2 spawn = verticalControl
                    ? new Vector2(bounds.xMin - MeteorSpawnOffset, Random.Range(bounds.yMin + MeteorSpawnOffset, bounds.yMax - MeteorSpawnOffset))
                    : new Vector2(Random.Range(bounds.xMin + MeteorSpawnOffset, bounds.xMax - MeteorSpawnOffset), bounds.yMax + MeteorSpawnOffset);
                Vector2 velocity = (verticalControl ? Vector2.right : Vector2.down) * (MeteorSpeed * ObjectSpeedScale);
                float meteorRotation = verticalControl ? MeteorVerticalZDegrees : BeamUpZDegrees;
                bool big = stage.BigMeteorSprite != null && Random.value < stage.BigMeteorChance;
                SpawnMeteor(spawn, velocity, meteorRotation, bounds, big);
                targetTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
                audioService?.PlayShootWarning();
            }

            MoveShots(deltaTime);
            MoveTargets(deltaTime);
            for (int targetIndex = targets.Count - 1; targetIndex >= 0; targetIndex--)
            {
                MovingObject target = targets[targetIndex];
                if (target.TelegraphRemaining > 0f) continue;
                bool destroyed = false;
                for (int shotIndex = shots.Count - 1; shotIndex >= 0; shotIndex--)
                {
                    if (!StageSprite.Overlaps(target.Sprite, shots[shotIndex].Sprite, 0.75f)) continue;
                    Vector2 impact = target.Sprite.Position;
                    bool wasBig = target.IsBig;
                    Vector2 targetVelocity = target.Velocity;
                    float targetRotation = target.Sprite.RotationZ;
                    ReturnShot(shotIndex);
                    ReleaseTarget(targetIndex);
                    OnMeteorBroken(impact);
                    if (wasBig)
                    {
                        SplitMeteor(impact, targetVelocity, targetRotation, bounds);
                    }

                    destroyed = true;
                    break;
                }

                if (destroyed) continue;
                if (StageSprite.Overlaps(player, target.Sprite, 0.8f))
                {
                    Vector2 impact = target.Sprite.Position;
                    ReleaseTarget(targetIndex);
                    OnTurretHit(impact);
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                // The defence line is the top of the ground band: a meteor that reaches it hits the base.
                Vector2 targetPosition = target.Sprite.Position;
                if (HeightAboveEdge(targetPosition, bounds) < stage.GroundThicknessPx)
                {
                    ReleaseTarget(targetIndex);
                    OnGroundImpact(targetPosition, bounds);
                    Context.ApplyDamage(Random.Range(9, 12));
                    if (!IsRunning)
                    {
                        return;
                    }
                }
            }

            RemoveOutsideShots(bounds, 80f);
            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerSprite();
            UpdateVisuals(deltaTime, horizontalInput);
        }

        protected override void OnGameStarted()
        {
            deployRemaining = DeploySeconds;
            ResetView();
            shotTimer = BeamFireInterval;
            targetTimer = 2f * SpawnIntervalScale;
            if (stage != null)
            {
                Burst(stage.DeployPuff, ToWorld(stage.Player.Position), 10);
            }

            audioService?.PlayShootDeploy();
        }

        protected override void OnGameStopped() => ReturnAll();

        protected override void OnGameReset()
        {
            deployRemaining = 0f;
            ResetView();
        }

        // ---- Spawning ---------------------------------------------------------------------------------------

        private void FireShot(Vector2 playerPosition)
        {
            Vector2 direction = verticalControl ? Vector2.left : Vector2.up;
            float beamRotation = verticalControl ? BeamLeftZDegrees : BeamUpZDegrees;
            SpawnShot(playerPosition + direction * BeamSpawnOffset, direction * BeamSpeed, beamRotation);
            audioService?.PlayShootCannon();

            recoilRemaining = RecoilSeconds;
            Vector3 muzzle = ToWorld(playerPosition + direction * (BeamSpawnOffset + 4f));
            Burst(stage.MuzzleFlash, muzzle, 1);
            Burst(stage.MuzzleSmoke, muzzle, 1);
        }

        private void SpawnShot(Vector2 position, Vector2 velocity, float rotationZ)
        {
            if (shotPool == null) return;
            StageSprite sprite = shotPool.Rent();
            sprite.Position = position;
            sprite.RotationZ = rotationZ;
            shots.Add(new MovingObject
            {
                Sprite = sprite,
                Velocity = velocity,
                ActiveSprite = sprite.Art,
                ActiveSize = sprite.SizePx,
                ActiveStartPosition = position,
                ActiveRotationZ = rotationZ
            });
        }

        /// <summary>Splits a broken big meteor into two basic ones that keep falling the same way, a little apart.</summary>
        private void SplitMeteor(Vector2 position, Vector2 velocity, float rotationZ, Rect bounds)
        {
            Vector2 sideways = new(-velocity.y, velocity.x);
            sideways = sideways.sqrMagnitude > 0.01f ? sideways.normalized : Vector2.right;
            const float splitOffset = 22f;
            SpawnMeteor(position + sideways * splitOffset, velocity, rotationZ, bounds, big: false, telegraph: false);
            SpawnMeteor(position - sideways * splitOffset, velocity, rotationZ, bounds, big: false, telegraph: false);
        }

        private void SpawnMeteor(Vector2 position, Vector2 velocity, float rotationZ, Rect bounds, bool big = false, bool telegraph = true)
        {
            if (targetPool == null) return;
            StageSprite sprite = targetPool.Rent();
            Sprite[] variants = stage.MeteorSprites;
            Sprite chosen = big ? stage.BigMeteorSprite : null;
            if (chosen == null && variants != null && variants.Length > 0)
            {
                chosen = variants[Random.Range(0, variants.Length)];
            }

            if (chosen != null)
            {
                sprite.Renderer.sprite = chosen;
                sprite.Refit();
            }

            if (big)
            {
                sprite.SizePx *= stage.BigMeteorScale;
            }

            Sprite telegraphSprite = stage.WarningSprite;
            telegraph &= telegraphSprite != null && MeteorTelegraphSeconds > 0f;
            Vector2 telegraphPosition = position;
            if (telegraph)
            {
                if (velocity.x > 0f) telegraphPosition.x = bounds.xMin + 24f;
                else if (velocity.x < 0f) telegraphPosition.x = bounds.xMax - 24f;
                else if (velocity.y > 0f) telegraphPosition.y = bounds.yMin + 24f;
                else if (velocity.y < 0f) telegraphPosition.y = bounds.yMax - 24f;
            }

            Sprite activeSprite = sprite.Art;
            Vector2 activeSize = sprite.SizePx;
            sprite.Position = telegraph ? telegraphPosition : position;
            sprite.RotationZ = rotationZ;
            if (telegraph)
            {
                sprite.SetArt(telegraphSprite, Color.white);
                sprite.SizePx = new Vector2(42f, 42f);
            }

            StageSprite guide = null;
            if (telegraph && guidePool != null)
            {
                // A faint lane across the stage shows where the meteor will come through.
                guide = guidePool.Rent();
                if (verticalControl)
                {
                    guide.SizePx = new Vector2(bounds.width, GuideThicknessPx);
                    guide.Position = new Vector2(0f, position.y);
                }
                else
                {
                    guide.SizePx = new Vector2(GuideThicknessPx, bounds.height);
                    guide.Position = new Vector2(position.x, 0f);
                }
            }

            targets.Add(new MovingObject
            {
                Sprite = sprite,
                Velocity = velocity,
                ActiveSprite = activeSprite,
                ActiveSize = activeSize,
                ActiveStartPosition = position,
                ActiveRotationZ = rotationZ,
                TelegraphRemaining = telegraph ? MeteorTelegraphSeconds : 0f,
                Guide = guide,
                IsBig = big
            });
            if (!telegraph)
            {
                sprite.Color = new Color(1f, 0.31f, 0.64f);
            }
        }

        // ---- Movement ---------------------------------------------------------------------------------------

        private void MoveShots(float deltaTime)
        {
            foreach (MovingObject item in shots)
            {
                item.Sprite.Position += item.Velocity * deltaTime;
            }
        }

        private void MoveTargets(float deltaTime)
        {
            foreach (MovingObject item in targets)
            {
                if (item.TelegraphRemaining > 0f)
                {
                    item.TelegraphRemaining = Mathf.Max(0f, item.TelegraphRemaining - deltaTime);
                    float phase = Mathf.PingPong(item.TelegraphRemaining * 8f, 1f);
                    item.Sprite.Color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    if (item.Guide != null)
                    {
                        item.Guide.Color = new Color(GuideColor.r, GuideColor.g, GuideColor.b, Mathf.Lerp(0.08f, 0.3f, phase));
                    }

                    if (item.TelegraphRemaining <= 0f)
                    {
                        item.Sprite.Position = item.ActiveStartPosition;
                        item.Sprite.RotationZ = item.ActiveRotationZ;
                        item.Sprite.SetArt(item.ActiveSprite, new Color(1f, 0.31f, 0.64f));
                        item.Sprite.SizePx = item.ActiveSize;
                        ReleaseGuide(item);
                        audioService?.PlayShootMeteorWhoosh();
                    }

                    continue;
                }

                item.Sprite.Position += item.Velocity * deltaTime;
                EmitTrail(item, deltaTime);
            }
        }

        private void RemoveOutsideShots(Rect bounds, float margin)
        {
            for (int index = shots.Count - 1; index >= 0; index--)
            {
                Vector2 position = shots[index].Sprite.Position;
                if (position.x > bounds.xMax + margin || position.x < bounds.xMin - margin ||
                    position.y > bounds.yMax + margin || position.y < bounds.yMin - margin) ReturnShot(index);
            }
        }

        private void ReturnShot(int index)
        {
            if ((uint)index >= (uint)shots.Count)
            {
                return;
            }

            MovingObject item = shots[index];
            shots.RemoveAt(index);
            shotPool.Return(item.Sprite);
        }

        private void ReleaseTarget(int index)
        {
            if ((uint)index >= (uint)targets.Count)
            {
                return;
            }

            MovingObject item = targets[index];
            targets.RemoveAt(index);
            ReleaseGuide(item);
            targetPool.Return(item.Sprite);
        }

        private void ReleaseGuide(MovingObject item)
        {
            if (item.Guide == null)
            {
                return;
            }

            guidePool?.Return(item.Guide);
            item.Guide = null;
        }

        private void ReturnAll()
        {
            for (int index = shots.Count - 1; index >= 0; index--) ReturnShot(index);
            for (int index = targets.Count - 1; index >= 0; index--) ReleaseTarget(index);
        }

        // ---- Events and effects -----------------------------------------------------------------------------

        private void OnMeteorBroken(Vector2 position)
        {
            destroyedTargets++;
            combo++;
            comboTimer = ComboWindowSeconds;
            Vector3 world = ToWorld(position);
            Burst(stage.MeteorBreak, world, 10);
            Burst(stage.MeteorDebris, world, 6);
            Burst(stage.MeteorSparks, world, 8);
            Burst(stage.ShockRing, world, 1);
            audioService?.PlayShootMeteorBreak(combo);
            hitStopRemaining = stage.HitStopSeconds;
            shake.Kick(0.1f, 2.5f);
        }

        private void OnTurretHit(Vector2 position)
        {
            combo = 0;
            damageFlash = DamageFlashSeconds;
            damagedSmokeRemaining = DamagedSmokeSeconds;
            Vector3 world = ToWorld(position);
            Burst(stage.TurretHitBurst, world, 16);
            Burst(stage.MeteorSparks, world, 10);
            Burst(stage.ShockRing, world, 1);
            audioService?.PlayShootTurretHit();
            shake.Kick(0.22f, 7f);
        }

        private void OnGroundImpact(Vector2 position, Rect bounds)
        {
            combo = 0;
            damageFlash = DamageFlashSeconds;
            shieldFlash = ShieldFlashSeconds;
            Vector2 ground = verticalControl
                ? new Vector2(bounds.xMax - stage.GroundThicknessPx, position.y)
                : new Vector2(position.x, bounds.yMin + stage.GroundThicknessPx);
            Vector3 world = ToWorld(ground);
            Burst(stage.GroundImpact, world, 20);
            Burst(stage.MeteorSparks, world, 10);
            Burst(stage.MeteorDebris, world, 5);
            Burst(stage.ShockRing, world, 1);
            audioService?.PlayShootGroundImpact();
            shake.Kick(0.28f, 9f);
        }

        private void EmitTrail(MovingObject item, float deltaTime)
        {
            if (stage.MeteorTrail == null)
            {
                return;
            }

            item.TrailTimer -= deltaTime;
            if (item.TrailTimer > 0f)
            {
                return;
            }

            item.TrailTimer = TrailInterval;
            Vector2 direction = item.Velocity.sqrMagnitude > 0.01f ? item.Velocity.normalized : -InwardDirection;
            Vector2 sideways = new(-direction.y, direction.x);
            Vector2 origin = item.Sprite.Position - direction * 18f + sideways * Random.Range(-8f, 8f);
            var emit = new ParticleSystem.EmitParams
            {
                position = ToWorld(origin),
                velocity = new Vector3(-direction.x, -direction.y, 0f) * Random.Range(0.1f, 0.4f),
                startSize = Random.Range(0.12f, 0.2f),
                startLifetime = Random.Range(0.25f, 0.4f),
                startColor = Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.35f, 0.15f), Random.value)
            };
            stage.MeteorTrail.Emit(emit, 1);
        }

        private void UpdateVisuals(float deltaTime, float axisInput)
        {
            if (stage == null)
            {
                return;
            }

            UpdateShield(deltaTime);
            PoseBarrel(deltaTime, axisInput);

            if (comboTimer > 0f)
            {
                comboTimer -= deltaTime;
                if (comboTimer <= 0f)
                {
                    combo = 0;
                }
            }

            if (damagedSmokeRemaining > 0f)
            {
                damagedSmokeRemaining -= deltaTime;
                smokeTimer -= deltaTime;
                if (smokeTimer <= 0f)
                {
                    smokeTimer = 0.07f;
                    Burst(stage.TurretSmoke, ToWorld(stage.Player.Position), 1);
                }
            }

            EmitStars(deltaTime);
            shake.Apply(stage.StageCamera, deltaTime);
        }

        private void UpdateShield(float deltaTime)
        {
            StageSprite shield = stage.ShieldLine;
            if (shield == null)
            {
                return;
            }

            shieldFlash = Mathf.Max(0f, shieldFlash - deltaTime);
            float pulse = 0.45f + 0.2f * Mathf.Sin(Time.unscaledTime * 3f);
            Color color = new(ShieldColor.r, ShieldColor.g, ShieldColor.b, pulse);
            if (shieldFlash > 0f)
            {
                color = Color.Lerp(color, new Color(1f, 0.5f, 0.4f, 1f), shieldFlash / ShieldFlashSeconds);
            }

            shield.Color = color;
        }

        /// <summary>The barrel leans into the move, kicks back after a shot and slides out when the game starts.</summary>
        private void PoseBarrel(float deltaTime, float axisInput)
        {
            StageSprite barrel = stage.Barrel;
            if (barrel == null)
            {
                return;
            }

            lean = Mathf.Lerp(lean, -Mathf.Clamp(axisInput, -1f, 1f) * stage.LeanDegrees, 1f - Mathf.Exp(-12f * deltaTime));
            float recoil = 0f;
            if (recoilRemaining > 0f)
            {
                recoilRemaining = Mathf.Max(0f, recoilRemaining - deltaTime);
                recoil = stage.RecoilPx * Mathf.Sin(Mathf.PI * 0.5f * (recoilRemaining / RecoilSeconds));
            }

            float deploy = 1f;
            if (deployRemaining > 0f)
            {
                deployRemaining = Mathf.Max(0f, deployRemaining - deltaTime);
                float t = Mathf.Clamp01(1f - deployRemaining / DeploySeconds);
                deploy = Mathf.Max(0.05f, t * t * (3f - 2f * t));
            }

            Vector2 forward = InwardDirection;
            float length = stage.Barrel.SizePx.y;
            barrel.Scale = new Vector2(1f, deploy);
            barrel.Position = stage.Player.Position + forward * (stage.BarrelForwardPx - recoil - (1f - deploy) * length * 0.5f);
            barrel.RotationZ = (verticalControl ? PlayerVerticalZDegrees : 0f) + lean;
        }

        private void EmitStars(float deltaTime)
        {
            if (laidOutBounds.width <= 0f || (stage.StarsFar == null && stage.StarsNear == null))
            {
                return;
            }

            float height = Depth + 8f;
            farStarTimer -= deltaTime;
            for (int guard = 0; farStarTimer <= 0f && guard < 4; guard++)
            {
                EmitStar(stage.StarsFar, FarStarSpeedPx, height, 0.02f, 0.04f);
                farStarTimer += 1f / FarStarsPerSecond;
            }

            nearStarTimer -= deltaTime;
            for (int guard = 0; nearStarTimer <= 0f && guard < 4; guard++)
            {
                EmitStar(stage.StarsNear, NearStarSpeedPx, height, 0.04f, 0.07f);
                nearStarTimer += 1f / NearStarsPerSecond;
            }
        }

        private void EmitStar(ParticleSystem system, float speedPx, float height, float sizeMin, float sizeMax)
        {
            if (system == null)
            {
                return;
            }

            float along = Random.Range(-EdgeLength * 0.5f, EdgeLength * 0.5f);
            var emit = new ParticleSystem.EmitParams
            {
                position = ToWorld(EdgePoint(along, height)),
                velocity = new Vector3(-InwardDirection.x, -InwardDirection.y, 0f) * (speedPx * Px),
                startLifetime = Mathf.Max(0.2f, height / speedPx),
                startSize = Random.Range(sizeMin, sizeMax),
                startColor = Color.Lerp(Color.white, new Color(0.7f, 0.85f, 1f), Random.value) * new Color(1f, 1f, 1f, Random.Range(0.5f, 1f))
            };
            system.Emit(emit, 1);
        }

        /// <summary>Fills the sky with stars already on their way down, so the first frame is not empty.</summary>
        private void SeedStars()
        {
            if (stage.StarsFar != null) stage.StarsFar.Clear(true);
            if (stage.StarsNear != null) stage.StarsNear.Clear(true);
            for (int index = 0; index < 60; index++)
            {
                EmitStar(stage.StarsFar, FarStarSpeedPx, Random.Range(stage.GroundThicknessPx, Depth), 0.02f, 0.04f);
            }

            for (int index = 0; index < 14; index++)
            {
                EmitStar(stage.StarsNear, NearStarSpeedPx, Random.Range(stage.GroundThicknessPx, Depth), 0.04f, 0.07f);
            }
        }

        // ---- Layout -----------------------------------------------------------------------------------------

        private Vector2 InwardDirection => verticalControl ? Vector2.left : Vector2.up;
        private Vector2 AlongDirection => verticalControl ? Vector2.up : Vector2.right;
        private float EdgeLength => verticalControl ? laidOutBounds.height : laidOutBounds.width;
        private float Depth => verticalControl ? laidOutBounds.width : laidOutBounds.height;

        /// <summary>A point on the stage in the defence-line frame: <paramref name="along"/> the line, <paramref name="height"/> above it.</summary>
        private Vector2 EdgePoint(float along, float height)
        {
            Vector2 origin = verticalControl ? new Vector2(laidOutBounds.xMax, 0f) : new Vector2(0f, laidOutBounds.yMin);
            return origin + AlongDirection * along + InwardDirection * height;
        }

        private float HeightAboveEdge(Vector2 position, Rect bounds)
        {
            return verticalControl ? bounds.xMax - position.x : position.y - bounds.yMin;
        }

        private Vector3 ToWorld(Vector2 px)
        {
            return stage.transform.TransformPoint(new Vector3(px.x * Px, px.y * Px, 0f));
        }

        /// <summary>Lays the ground, skyline, shield, planet and nebula along the defence line; redone when the slot is resized.</summary>
        private void EnsureLayout(Rect bounds)
        {
            if (stage == null || bounds.width <= 0f || bounds.height <= 0f || bounds == laidOutBounds)
            {
                return;
            }

            laidOutBounds = bounds;
            float rotation = verticalControl ? PlayerVerticalZDegrees : 0f;
            float edge = EdgeLength;
            float ground = stage.GroundThicknessPx;
            float skyline = stage.SkylineHeightPx;
            Place(stage.Ground, EdgePoint(0f, ground * 0.5f), new Vector2(edge + 40f, ground), rotation);
            Place(stage.Skyline, EdgePoint(0f, ground + skyline * 0.5f), new Vector2(edge + 20f, skyline), rotation);
            Place(stage.ShieldLine, EdgePoint(0f, ground), new Vector2(edge + 40f, 3f), rotation);

            PlaceDecor(stage.Nebula, EdgePoint(-edge * 0.2f, Depth * 0.62f), stage.NebulaSizePx);
            PlaceDecor(stage.Planet, EdgePoint(edge * 0.3f, Depth * 0.8f), stage.PlanetSizePx);
            SeedStars();
        }

        private static void Place(StageSprite item, Vector2 position, Vector2 size, float rotation)
        {
            if (item == null)
            {
                return;
            }

            item.SizePx = size;
            item.Position = position;
            item.RotationZ = rotation;
        }

        private static void PlaceDecor(SpriteRenderer decor, Vector2 position, Vector2 sizePx)
        {
            if (decor == null)
            {
                return;
            }

            FlightStageView.FitToSize(decor.transform, decor.sprite, sizePx);
            decor.transform.localPosition = new Vector3(position.x * Px, position.y * Px, 0f);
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

        // ---- Reset ------------------------------------------------------------------------------------------

        private void ResetView()
        {
            ReturnAll();
            movement.Reset();
            destroyedTargets = 0;
            damageFlash = 0f;
            hitStopRemaining = 0f;
            recoilRemaining = 0f;
            shieldFlash = 0f;
            damagedSmokeRemaining = 0f;
            comboTimer = 0f;
            combo = 0;
            lean = 0f;
            shake.Reset();
            ClearEffects();
            if (host != null)
            {
                EnsureLayout(host.BoundsPx);
            }

            RefreshPlayerHome();
            RefreshPlayerSprite();
            UpdateVisuals(0f, 0f);
        }

        private void ClearEffects()
        {
            if (stage == null)
            {
                return;
            }

            foreach (ParticleSystem system in new[]
                     {
                         stage.MuzzleFlash, stage.MuzzleSmoke, stage.MeteorTrail, stage.MeteorBreak, stage.MeteorDebris,
                         stage.MeteorSparks, stage.ShockRing, stage.TurretHitBurst, stage.TurretSmoke, stage.GroundImpact,
                         stage.DeployPuff
                     })
            {
                if (system != null)
                {
                    system.Clear(true);
                }
            }
        }

        private void RefreshPlayerHome()
        {
            if (stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            Vector2 size = stage.Player.SizePx;
            stage.Player.Position = verticalControl
                ? new Vector2(bounds.xMax - size.x * PlayerEdgeInset - EdgeSafetyPadding, 0f)
                : new Vector2(0f, bounds.yMin + size.y * PlayerEdgeInset + EdgeSafetyPadding);
            ApplyPlayerOrientation();
        }

        private void ApplyPlayerOrientation()
        {
            if (stage == null)
            {
                return;
            }

            stage.Player.Scale = Vector2.one;
            stage.Player.RotationZ = verticalControl ? PlayerVerticalZDegrees : 0f;
        }

        private void RefreshPlayerSprite()
        {
            if (stage == null)
            {
                return;
            }

            Sprite sprite = damageFlash > 0f && stage.PlayerHitSprite != null ? stage.PlayerHitSprite : normalPlayerSprite;
            stage.Player.SetArt(sprite, PlayerFallback);
        }
    }
}
