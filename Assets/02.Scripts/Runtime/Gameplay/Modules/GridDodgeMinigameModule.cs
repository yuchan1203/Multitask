using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// Grid dodge: step around a 5x5 board while arrows slide across its rows and columns. The scene is a world stage
    /// (<see cref="GridDodgeStageLayout"/>) rendered into the slot by a <see cref="WorldStageHost"/>; every position is in
    /// reference pixels (1 world unit = 100 pixels).
    /// </summary>
    public sealed class GridDodgeMinigameModule : MinigameModuleBase, IStageEffectsTicker
    {
        /// <summary>Grid cell centers from grid-background.svg viewBox width 280.</summary>
        private static readonly float[] CellCenterFractions = { 28f / 280f, 84f / 280f, 140f / 280f, 196f / 280f, 252f / 280f };
        private const float HazardSpeed = 60f;
        // Hazard SVG points up; Unity Z is CCW. These face the travel direction.
        private const float ArrowUpZDegrees = 0f;
        private const float ArrowDownZDegrees = 180f;
        private const float ArrowRightZDegrees = 270f;
        private const float ArrowLeftZDegrees = 90f;

        private sealed class HazardState
        {
            public StageSprite Sprite;
            public Vector2 Velocity;
            public float RippleTimer;
        }

        /// <summary>A short-lived picture (ripple, splash, bubble): grows, drifts and fades out. Looks only; never collides.</summary>
        private sealed class FxState
        {
            public StageSprite Sprite;
            public float Age;
            public float Life;
            public float FromSize;
            public float ToSize;
            public float Alpha;
            public Vector2 Velocity;
        }

        private const float FinTrailInterval = 0.3f;
        private const int RippleOrder = 1;
        private const int SplashOrder = 4;
        private const int BubbleOrder = 5;
        /// <summary>Behind the board (-10) and its border (-11): the drifting light only shows on the water around the zone.</summary>
        private const int ShimmerOrder = -12;

        private readonly List<HazardState> hazards = new();
        private readonly List<FxState> effects = new();
        private readonly GridMovementModel grid = new();
        private WorldStageHost host;
        private GridDodgeStageLayout stage;
        private StageSpritePool pool;
        private StageSpritePool fxPool;
        private StageSprite shimmerA;
        private StageSprite shimmerB;
        private Vector2 shimmerFittedFor;
        private Sprite playerSprite;
        private float effectClock;
        private GameAudioService audioService;
        private Key leftKey = Key.LeftArrow;
        private Key rightKey = Key.RightArrow;
        private Key downKey = Key.DownArrow;
        private Key upKey = Key.UpArrow;
        private float spawnTimer;
        private float inputCooldown;
        private float damageFlash;

        public Vector2Int CurrentCell => grid.Cell;
        public int ActiveHazardCount => hazards.Count;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerPositionPx => stage == null ? Vector2.zero : stage.Player.Position;

        public void ConfigureStage(WorldStageHost stageHost, GridDodgeStageLayout layout, Key left, Key right, Key down, Key up, GameAudioService audio)
        {
            host = stageHost;
            stage = layout;
            pool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            fxPool = new StageSpritePool(stage.SpawnTemplate, stage.transform);
            playerSprite = stage.Player.Art;
            leftKey = left;
            rightKey = right;
            downKey = down;
            upKey = up;
            audioService = audio;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            RefreshPlayerPosition();
            CreateShimmer();
        }

        /// <summary>Where a cell's centre is on the stage, for bots and tests.</summary>
        public float CellCenterPx(int cell) => CellAxis(cell);

        public void CopyHazards(List<StageObjectSnapshot> into)
        {
            into.Clear();
            foreach (HazardState hazard in hazards)
            {
                into.Add(new StageObjectSnapshot(hazard.Sprite.Position, hazard.Velocity));
            }
        }

        private void Update()
        {
            if (!HasGameplayInput)
            {
                return;
            }

            Vector2Int direction = Vector2Int.zero;
            if (Context.Input.WasKeyPressedThisFrame(leftKey)) direction.x = -1;
            else if (Context.Input.WasKeyPressedThisFrame(rightKey)) direction.x = 1;
            if (Context.Input.WasKeyPressedThisFrame(downKey)) direction.y = -1;
            else if (Context.Input.WasKeyPressedThisFrame(upKey)) direction.y = 1;
            TickGame(Time.deltaTime, direction);
            TickEffects(Time.deltaTime);
        }

        public void TickGame(float deltaTime, Vector2Int direction)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            inputCooldown = Mathf.Max(0f, inputCooldown - deltaTime);
            if (direction != Vector2Int.zero && inputCooldown <= 0f)
            {
                Vector2 previousPosition = stage.Player.Position;
                if (grid.Move(direction))
                {
                    inputCooldown = 0.2f;
                    RefreshPlayerPosition();
                    audioService?.PlayGridMove();
                    SpawnFx(stage.RippleSprite, previousPosition, 14f, 40f, 0.5f, 0.45f, RippleOrder, Vector2.zero);
                    SpawnFx(stage.RippleSprite, stage.Player.Position, 20f, 62f, 0.45f, 0.85f, RippleOrder, Vector2.zero);
                }
            }

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnHazard();
                spawnTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
            }

            Rect bounds = host.BoundsPx;
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                HazardState hazard = hazards[index];
                Vector2 before = hazard.Sprite.Position;
                hazard.Sprite.Position += hazard.Velocity * deltaTime;
                TickFinTrail(hazard, deltaTime);
                if (StageSprite.Overlaps(stage.Player, hazard.Sprite, 0.78f))
                {
                    SpawnHitEffects();
                    ReturnHazard(index);
                    audioService?.PlayGridHit();
                    damageFlash = 0.18f;
                    Context.ApplyDamage(Random.Range(4, 7));
                    if (!IsRunning)
                    {
                        return;
                    }

                    continue;
                }

                CheckNearMiss(hazard, before);

                Vector2 position = hazard.Sprite.Position;
                if (position.x < bounds.xMin - 70f || position.x > bounds.xMax + 70f ||
                    position.y < bounds.yMin - 70f || position.y > bounds.yMax + 70f)
                {
                    ReturnHazard(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            RefreshPlayerColor();
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 2f * SpawnIntervalScale;
        }

        protected override void OnGameStopped()
        {
            ReturnAllHazards();
            ClearEffects();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void SpawnHazard()
        {
            if (stage == null || pool == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            int side = Random.Range(0, 4);
            int cell = Random.Range(GridMovementModel.MinimumCell, GridMovementModel.MaximumCell + 1);
            float speed = HazardSpeed * ObjectSpeedScale;
            Vector2 position;
            Vector2 velocity;
            float rotationZ;
            if (side < 2)
            {
                position = new Vector2(side == 0 ? bounds.xMin - 40f : bounds.xMax + 40f, CellAxis(cell));
                velocity = new Vector2(side == 0 ? speed : -speed, 0f);
                rotationZ = side == 0 ? ArrowRightZDegrees : ArrowLeftZDegrees;
            }
            else
            {
                position = new Vector2(CellAxis(cell), side == 2 ? bounds.yMin - 40f : bounds.yMax + 40f);
                velocity = new Vector2(0f, side == 2 ? speed : -speed);
                rotationZ = side == 2 ? ArrowUpZDegrees : ArrowDownZDegrees;
            }

            StageSprite sprite = pool.Rent();
            sprite.Position = position;
            sprite.RotationZ = rotationZ;
            sprite.SetArt(stage.SpawnTemplate.Art, new Color(1f, 0.28f, 0.6f));
            hazards.Add(new HazardState { Sprite = sprite, Velocity = velocity });
            audioService?.PlayGridFinWarning();
        }

        /// <summary>The fin leaves a faint ring behind it every so often, so the water looks like water.</summary>
        private void TickFinTrail(HazardState hazard, float deltaTime)
        {
            hazard.RippleTimer -= deltaTime;
            if (hazard.RippleTimer > 0f)
            {
                return;
            }

            hazard.RippleTimer = FinTrailInterval;
            Vector2 behind = hazard.Velocity.sqrMagnitude > 0.01f ? -hazard.Velocity.normalized * 18f : Vector2.zero;
            SpawnFx(stage.RippleSprite, hazard.Sprite.Position + behind, 10f, 30f, 0.55f, 0.4f, RippleOrder, Vector2.zero);
        }

        /// <summary>A fin that crosses the player's row or column one cell over is a near miss: splash and a splash sound, no rule change.</summary>
        private void CheckNearMiss(HazardState hazard, Vector2 before)
        {
            Vector2 now = hazard.Sprite.Position;
            Vector2 player = stage.Player.Position;
            bool horizontal = Mathf.Abs(hazard.Velocity.x) > Mathf.Abs(hazard.Velocity.y);
            float alongBefore = horizontal ? before.x - player.x : before.y - player.y;
            float alongNow = horizontal ? now.x - player.x : now.y - player.y;
            if (alongBefore * alongNow > 0f || Mathf.Approximately(alongBefore, alongNow))
            {
                return;
            }

            float spacing = Mathf.Abs(CellAxis(GridMovementModel.MinimumCell + 1) - CellAxis(GridMovementModel.MinimumCell));
            float across = Mathf.Abs(horizontal ? now.y - player.y : now.x - player.x);
            if (across < spacing * 0.5f || across > spacing * 1.5f)
            {
                return;
            }

            audioService?.PlayGridNearMiss();
            SpawnFx(stage.SplashSprite, horizontal ? new Vector2(player.x, now.y) : new Vector2(now.x, player.y),
                14f, 38f, 0.32f, 0.9f, SplashOrder, Vector2.zero);
        }

        private void SpawnHitEffects()
        {
            Vector2 at = stage.Player.Position;
            SpawnFx(stage.SplashSprite, at, 26f, 74f, 0.4f, 1f, SplashOrder, Vector2.zero);
            SpawnFx(stage.RippleSprite, at, 24f, 84f, 0.6f, 0.9f, RippleOrder, Vector2.zero);
            for (int index = 0; index < 6; index++)
            {
                Vector2 offset = new(Random.Range(-14f, 14f), Random.Range(-10f, 10f));
                float size = Random.Range(6f, 11f);
                SpawnFx(stage.BubbleSprite, at + offset, size, size * 1.15f, Random.Range(0.6f, 1f), 0.9f, BubbleOrder,
                    new Vector2(Random.Range(-14f, 14f), Random.Range(26f, 56f)));
            }
        }

        private void SpawnFx(Sprite art, Vector2 position, float fromSize, float toSize, float life, float alpha, int order, Vector2 velocity)
        {
            if (art == null || fxPool == null)
            {
                return;
            }

            StageSprite sprite = fxPool.Rent();
            sprite.name = "GridFx";
            sprite.Renderer.sortingOrder = order;
            sprite.SetArt(art, Color.white);
            sprite.SizePx = new Vector2(fromSize, fromSize);
            sprite.Position = position;
            sprite.RotationZ = 0f;
            sprite.Color = new Color(1f, 1f, 1f, alpha);
            effects.Add(new FxState
            {
                Sprite = sprite,
                Life = Mathf.Max(0.05f, life),
                FromSize = fromSize,
                ToSize = toSize,
                Alpha = alpha,
                Velocity = velocity
            });
        }

        /// <summary>Everything that is only for looks: the duck bobbing, rings and splashes fading, the light on the water.</summary>
        public void TickEffects(float deltaTime)
        {
            if (stage == null)
            {
                return;
            }

            effectClock += deltaTime;
            stage.Player.RotationZ = Mathf.Sin(effectClock * 3.1f) * 3.2f;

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
                fx.Sprite.Position += fx.Velocity * deltaTime;
                fx.Sprite.Color = new Color(1f, 1f, 1f, fx.Alpha * (1f - t) * (1f - t * 0.3f));
            }

            TickShimmer();
        }

        private void ClearEffects()
        {
            for (int index = effects.Count - 1; index >= 0; index--)
            {
                fxPool?.Return(effects[index].Sprite);
            }

            effects.Clear();
            if (stage != null)
            {
                stage.Player.RotationZ = 0f;
            }
        }

        private void CreateShimmer()
        {
            if (stage == null || fxPool == null || stage.CausticsSprite == null)
            {
                return;
            }

            shimmerA = CreateShimmerLayer(false);
            shimmerB = CreateShimmerLayer(true);
        }

        private StageSprite CreateShimmerLayer(bool mirrored)
        {
            StageSprite layer = fxPool.Rent();
            layer.name = "GridShimmer";
            layer.Renderer.sortingOrder = ShimmerOrder;
            layer.SetArt(stage.CausticsSprite, Color.white);
            layer.Scale = new Vector2(mirrored ? -1f : 1f, mirrored ? -1f : 1f);
            return layer;
        }

        /// <summary>Two layers of light drift slowly against each other. The size follows the slot, which may only be laid out after setup.</summary>
        private void TickShimmer()
        {
            if (shimmerA == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            if (bounds.size.sqrMagnitude < 1f)
            {
                return;
            }

            if (bounds.size != shimmerFittedFor)
            {
                shimmerFittedFor = bounds.size;
                Sprite art = stage.CausticsSprite;
                Vector2 native = art.rect.size / art.pixelsPerUnit * WorldStageHost.PixelsPerUnit;
                float cover = Mathf.Max(bounds.width * 1.2f / native.x, bounds.height * 1.2f / native.y);
                shimmerA.SizePx = native * cover;
                shimmerB.SizePx = native * cover;
            }

            shimmerA.Position = new Vector2(Mathf.Sin(effectClock * 0.35f) * 18f, Mathf.Cos(effectClock * 0.27f) * 8f);
            shimmerB.Position = new Vector2(-Mathf.Sin(effectClock * 0.3f + 1f) * 16f, Mathf.Sin(effectClock * 0.4f) * 7f);
            shimmerA.Color = new Color(1f, 1f, 1f, 0.2f + 0.05f * Mathf.Sin(effectClock * 0.9f));
            shimmerB.Color = new Color(1f, 1f, 1f, 0.15f + 0.05f * Mathf.Sin(effectClock * 0.7f + 2f));
        }

        private float CellAxis(int cell)
        {
            int clamped = Mathf.Clamp(cell - GridMovementModel.MinimumCell, 0, CellCenterFractions.Length - 1);
            return (CellCenterFractions[clamped] - 0.5f) * stage.Board.SizePx.x;
        }

        private void RefreshPlayerPosition()
        {
            if (stage != null)
            {
                stage.Player.Position = new Vector2(CellAxis(grid.Cell.x), CellAxis(grid.Cell.y));
            }
        }

        private void RefreshPlayerColor()
        {
            if (stage == null)
            {
                return;
            }

            bool hit = damageFlash > 0f;
            if (playerSprite != null && stage.PlayerHitSprite != null)
            {
                stage.Player.SetArt(hit ? stage.PlayerHitSprite : playerSprite, Color.white);
                return;
            }

            stage.Player.Color = hit
                ? new Color(1f, 0.28f, 0.36f)
                : stage.Player.HasArt ? Color.white : new Color(0.65f, 1f, 0.35f);
        }

        private void ReturnHazard(int index)
        {
            if ((uint)index >= (uint)hazards.Count)
            {
                return;
            }

            HazardState hazard = hazards[index];
            hazards.RemoveAt(index);
            pool.Return(hazard.Sprite);
        }

        private void ReturnAllHazards()
        {
            for (int index = hazards.Count - 1; index >= 0; index--)
            {
                ReturnHazard(index);
            }
        }

        private void ResetView()
        {
            ReturnAllHazards();
            ClearEffects();
            grid.Reset();
            damageFlash = 0f;
            inputCooldown = 0f;
            RefreshPlayerPosition();
            RefreshPlayerColor();
        }
    }
}
