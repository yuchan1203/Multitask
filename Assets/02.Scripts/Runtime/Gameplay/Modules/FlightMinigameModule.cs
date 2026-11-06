using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Minigames;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Gameplay
{
    /// <summary>
    /// A bird (the player) flaps through the sky and dodges airplanes flying in from the right. The scene is a world
    /// stage (<see cref="FlightStageView"/>) rendered into the slot by a <see cref="WorldStageHost"/>; the camera clips
    /// it, so airplanes spawn and despawn fully outside the view and never pop in or out. All movement is in reference
    /// pixels (1 world unit = 100 pixels), the same numbers as the Scratch-based tuning.
    /// </summary>
    public sealed class FlightMinigameModule : MinigameModuleBase
    {
        public readonly struct ObstacleSnapshot
        {
            public ObstacleSnapshot(Vector2 position, float height)
            {
                Position = position;
                Height = height;
            }

            public Vector2 Position { get; }
            public float Height { get; }
        }

        private sealed class Obstacle
        {
            public GameObject Instance;
            public Transform Tf;
            public SpriteRenderer Renderer;
            public Collider2D Shape;
            public ParticleSystem Trail;
            public float Speed;
            public float TelegraphRemaining;
            public Vector2 ActiveSize;
            public Vector2 ActiveStartPosition;
            public bool Hit;
            public float HitBlink;
        }

        private sealed class Cloud
        {
            public Transform Tf;
            public SpriteRenderer Renderer;
            public float Speed;
            public float Width;
        }

        private const float PlaneAspectFallback = 1.7f;
        private const float EdgeMargin = 2f;
        private const float WarningSizePx = 42f;
        private const int CloudCount = 5;
        private const float Px = 1f / WorldStageHost.PixelsPerUnit;

        private readonly List<Obstacle> obstacles = new();
        private readonly Stack<Obstacle> idleObstacles = new();
        private readonly List<Cloud> clouds = new();
        private readonly FlightMotionModel motion = new();
        private WorldStageHost host;
        private FlightStageView stage;
        private GameAudioService audioService;
        private Key flapKey = Key.Numpad0;
        private Sprite warningSprite;
        private Transform cloudRoot;
        private float spawnTimer;
        private float damageFlash;

        public float PlayerHeight => motion.Position;
        public int ActiveObstacleCount => obstacles.Count;
        public int CloudsShown => clouds.Count;
        public Rect BoundsPx => host != null ? host.BoundsPx : default;
        public Vector2 PlayerSizePx => stage != null ? stage.BirdSizePx : Vector2.zero;
        public Vector2 PlayerPositionPx => stage != null ? (Vector2)stage.Bird.transform.localPosition / Px : Vector2.zero;

        public void ConfigureStage(WorldStageHost stageHost, FlightStageView view, Key actionKey, GameAudioService audio,
            Sprite obstacleWarningSprite = null)
        {
            host = stageHost;
            stage = view;
            flapKey = actionKey;
            audioService = audio;
            warningSprite = obstacleWarningSprite != null ? obstacleWarningSprite : view.WarningSprite;
            if (stage.StageCamera != null)
            {
                host.AttachCamera(stage.StageCamera);
            }

            cloudRoot = new GameObject("Clouds").transform;
            cloudRoot.SetParent(stage.transform, false);
            RefreshPlayerPosition();
        }

        /// <summary>Copies where the planes are (reference pixels), for bots that play the game.</summary>
        public void CopyObstacles(List<ObstacleSnapshot> into)
        {
            into.Clear();
            foreach (Obstacle obstacle in obstacles)
            {
                if (obstacle.TelegraphRemaining > 0f)
                {
                    continue;
                }

                into.Add(new ObstacleSnapshot((Vector2)obstacle.Tf.localPosition / Px, obstacle.ActiveSize.y));
            }
        }

        private void Update()
        {
            if (HasGameplayInput)
            {
                TickGame(Time.deltaTime, Context.Input.WasKeyPressedThisFrame(flapKey));
            }
        }

        public void TickGame(float deltaTime, bool flap)
        {
            if (!IsRunning || stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            float verticalMargin = stage.BirdSizePx.y * 0.5f;
            motion.Step(deltaTime, flap, bounds.yMin + verticalMargin, bounds.yMax - verticalMargin, out _);
            RefreshPlayerPosition();
            if (flap)
            {
                audioService?.PlayFlightFlap();
                EmitFlapPuffs();
            }

            // The source clamps to floor/ceiling; only an obstacle collision costs health.

            spawnTimer -= deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnObstacle(bounds);
                spawnTimer = Random.Range(2f, 4f) * SpawnIntervalScale;
            }

            TickClouds(deltaTime, bounds);

            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                Obstacle obstacle = obstacles[index];
                if (obstacle.TelegraphRemaining > 0f)
                {
                    obstacle.TelegraphRemaining = Mathf.Max(0f, obstacle.TelegraphRemaining - deltaTime);
                    float phase = Mathf.PingPong(obstacle.TelegraphRemaining * 8f, 1f);
                    obstacle.Renderer.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.3f), phase);
                    if (obstacle.TelegraphRemaining <= 0f)
                    {
                        ActivateObstacle(obstacle);
                    }
                    continue;
                }

                obstacle.Tf.localPosition += Vector3.left * (obstacle.Speed * deltaTime * Px);
                if (!obstacle.Hit && SpriteHitShape.Overlaps(stage.BirdShape, obstacle.Shape))
                {
                    // The plane keeps flying past; only its collision is switched off so one plane costs health once.
                    obstacle.Hit = true;
                    obstacle.HitBlink = 0.6f;
                    obstacle.Shape.enabled = false;
                    EmitFeatherBurst();
                    ApplyHit(4, 7);
                    if (!IsRunning)
                    {
                        return;
                    }
                }

                if (obstacle.Hit)
                {
                    obstacle.HitBlink = Mathf.Max(0f, obstacle.HitBlink - deltaTime);
                    float alpha = obstacle.HitBlink > 0f ? Mathf.Lerp(0.35f, 1f, Mathf.PingPong(obstacle.HitBlink * 14f, 1f)) : 1f;
                    obstacle.Renderer.color = new Color(1f, 1f, 1f, alpha);
                }

                if (obstacle.Tf.localPosition.x / Px < bounds.xMin - obstacle.ActiveSize.x * 0.5f - EdgeMargin)
                {
                    ReturnObstacle(index);
                }
            }

            damageFlash = Mathf.Max(0f, damageFlash - deltaTime);
            stage.Bird.color = damageFlash > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;
        }

        protected override void OnGameStarted()
        {
            ResetView();
            spawnTimer = 2f * SpawnIntervalScale;
            ScatterClouds();
        }

        protected override void OnGameStopped()
        {
            ReturnAllObstacles();
        }

        protected override void OnGameReset()
        {
            ResetView();
        }

        private void OnDestroy()
        {
            // The stage is destroyed by its host; nothing of this module lives outside it.
            obstacles.Clear();
            idleObstacles.Clear();
        }

        // ---- Bird -----------------------------------------------------------------------------------------

        private void RefreshPlayerPosition()
        {
            if (stage == null || host == null)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            float x = bounds.xMin + Mathf.Max(stage.BirdSizePx.x * 0.5f + 4f, 16f);
            Transform bird = stage.Bird.transform;
            bird.localPosition = new Vector3(x * Px, motion.Position * Px, 0f);
            bird.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(motion.Velocity * 0.045f, -18f, 18f));
        }

        private void ApplyHit(int minimumInclusive, int maximumExclusive)
        {
            Context.ApplyDamage(Random.Range(minimumInclusive, maximumExclusive));
            audioService?.PlayFlightHit();
            damageFlash = 0.2f;
        }

        private void ResetView()
        {
            ReturnAllObstacles();
            motion.Reset();
            damageFlash = 0f;
            if (stage != null)
            {
                stage.Bird.color = Color.white;
            }

            RefreshPlayerPosition();
        }

        // ---- Airplanes -------------------------------------------------------------------------------------

        private Obstacle RentObstacle()
        {
            if (idleObstacles.Count > 0)
            {
                Obstacle idle = idleObstacles.Pop();
                idle.Instance.SetActive(true);
                return idle;
            }

            GameObject instance = Instantiate(stage.PlaneTemplate.gameObject, stage.transform);
            instance.name = "Plane";
            instance.SetActive(true);
            return new Obstacle
            {
                Instance = instance,
                Tf = instance.transform,
                Renderer = instance.GetComponent<SpriteRenderer>(),
                Shape = instance.GetComponent<Collider2D>(),
                Trail = instance.GetComponentInChildren<ParticleSystem>()
            };
        }

        private void SpawnObstacle(Rect bounds)
        {
            if (stage.PlaneTemplate == null)
            {
                return;
            }

            Obstacle obstacle = RentObstacle();
            Sprite planeSprite = stage.PlaneTemplate.sprite;
            float planeHeight = Mathf.Clamp(bounds.height * 0.38f, 100f, 130f);
            float aspect = planeSprite != null ? planeSprite.rect.width / planeSprite.rect.height : PlaneAspectFallback;
            obstacle.ActiveSize = new Vector2(planeHeight * aspect, planeHeight);
            float halfHeight = planeHeight * 0.5f;
            float spawnY = Random.Range(bounds.yMin + halfHeight, bounds.yMax - halfHeight);
            // Fully outside the camera view, so the plane slides in instead of popping in.
            obstacle.ActiveStartPosition = new Vector2(bounds.xMax + obstacle.ActiveSize.x * 0.5f + EdgeMargin, spawnY);
            obstacle.Speed = 120f * ObjectSpeedScale;
            obstacle.Hit = false;
            obstacle.HitBlink = 0f;
            obstacle.TelegraphRemaining = warningSprite != null ? 0.72f : 0f;
            obstacles.Add(obstacle);

            if (obstacle.TelegraphRemaining > 0f)
            {
                obstacle.Renderer.sprite = warningSprite;
                obstacle.Renderer.color = Color.white;
                obstacle.Shape.enabled = false;
                FlightStageView.FitToSize(obstacle.Tf, warningSprite, new Vector2(WarningSizePx, WarningSizePx));
                obstacle.Tf.localPosition = new Vector3((bounds.xMax - 24f) * Px, spawnY * Px, 0f);
                obstacle.Tf.localRotation = Quaternion.identity;
            }
            else
            {
                ActivateObstacle(obstacle);
            }

            audioService?.PlayFlightPlane();
        }

        private void ActivateObstacle(Obstacle obstacle)
        {
            obstacle.Renderer.sprite = stage.PlaneTemplate.sprite;
            obstacle.Renderer.color = Color.white;
            FlightStageView.FitToSize(obstacle.Tf, stage.PlaneTemplate.sprite, obstacle.ActiveSize);
            obstacle.Tf.localPosition = new Vector3(obstacle.ActiveStartPosition.x * Px, obstacle.ActiveStartPosition.y * Px, 0f);
            obstacle.Shape.enabled = true;
            if (obstacle.Trail != null)
            {
                obstacle.Trail.Clear(true);
                obstacle.Trail.Play(true);
            }
        }

        private void ReturnObstacle(int index)
        {
            if ((uint)index >= (uint)obstacles.Count)
            {
                return;
            }

            Obstacle obstacle = obstacles[index];
            obstacles.RemoveAt(index);
            obstacle.Shape.enabled = false;
            if (obstacle.Trail != null)
            {
                obstacle.Trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            obstacle.Instance.SetActive(false);
            idleObstacles.Push(obstacle);
        }

        private void ReturnAllObstacles()
        {
            for (int index = obstacles.Count - 1; index >= 0; index--)
            {
                ReturnObstacle(index);
            }
        }

        // ---- Background clouds -----------------------------------------------------------------------------

        private void ScatterClouds()
        {
            if (stage == null || host == null || stage.Clouds == null || stage.Clouds.Length == 0)
            {
                return;
            }

            Rect bounds = host.BoundsPx;
            while (clouds.Count < CloudCount)
            {
                SpriteRenderer renderer = FlightStageView.CreateSprite($"Cloud{clouds.Count + 1}", cloudRoot, null, -10);
                if (stage.SpriteMaterial != null)
                {
                    renderer.sharedMaterial = stage.SpriteMaterial;
                }

                clouds.Add(new Cloud { Tf = renderer.transform, Renderer = renderer });
            }

            foreach (Cloud cloud in clouds)
            {
                RandomizeCloud(cloud, bounds, Random.Range(bounds.xMin, bounds.xMax));
            }
        }

        private void RandomizeCloud(Cloud cloud, Rect bounds, float x)
        {
            Sprite sprite = stage.Clouds[Random.Range(0, stage.Clouds.Length)];
            if (sprite == null)
            {
                return;
            }

            float scale = Random.Range(0.8f, 1.9f);
            cloud.Renderer.sprite = sprite;
            cloud.Renderer.color = new Color(1f, 1f, 1f, Random.Range(0.55f, 0.95f));
            cloud.Width = sprite.rect.width / sprite.pixelsPerUnit * scale / Px;
            cloud.Tf.localScale = new Vector3(scale, scale, 1f);
            float y = Random.Range(bounds.yMin + bounds.height * 0.1f, bounds.yMax - bounds.height * 0.1f);
            cloud.Tf.localPosition = new Vector3(x * Px, y * Px, 0f);
            // Bigger clouds read as closer and drift faster; all stay slower than the planes.
            cloud.Speed = Mathf.Lerp(10f, 36f, Mathf.InverseLerp(0.8f, 1.9f, scale));
        }

        private void TickClouds(float deltaTime, Rect bounds)
        {
            foreach (Cloud cloud in clouds)
            {
                cloud.Tf.localPosition += Vector3.left * (cloud.Speed * deltaTime * Px);
                if (cloud.Tf.localPosition.x / Px < bounds.xMin - cloud.Width * 0.5f - EdgeMargin)
                {
                    RandomizeCloud(cloud, bounds, bounds.xMax + cloud.Width * 0.5f + EdgeMargin + Random.Range(0f, bounds.width * 0.3f));
                }
            }
        }

        // ---- Effects ---------------------------------------------------------------------------------------

        private void EmitFlapPuffs()
        {
            if (stage.FlapPuffs == null)
            {
                return;
            }

            Transform bird = stage.Bird.transform;
            stage.FlapPuffs.transform.position = bird.position + new Vector3(-stage.BirdSizePx.x * 0.3f * Px, -stage.BirdSizePx.y * 0.25f * Px, 0f);
            stage.FlapPuffs.Emit(3);
        }

        private void EmitFeatherBurst()
        {
            if (stage.FeatherBurst == null)
            {
                return;
            }

            stage.FeatherBurst.transform.position = stage.Bird.transform.position;
            stage.FeatherBurst.Emit(10);
        }
    }
}
