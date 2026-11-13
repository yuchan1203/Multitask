using System.Linq;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds Assets/03.Prefabs/Minigames/Stage/ShootStage.prefab: the world stage of the shoot family (a turret
    /// defending a city from meteors) with its vector pictures, backdrop and particle systems. After generation the
    /// prefab is the source of truth; regenerating it overwrites manual edits.
    /// </summary>
    public static class ShootStagePrefabBuilder
    {
        public const string PrefabPath = FlightStagePrefabBuilder.StageFolder + "/ShootStage.prefab";
        public const string SpriteFolder = "Assets/04.Sprites/Shoot";
        private const string WarningSpritePath = "Assets/04.Sprites/Shoot/shoot-warning.svg";

        [MenuItem("Multitask/Stage/Rebuild Shoot Stage Prefab")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("쏘기 무대 프리팹 다시 만들기",
                    "ShootStage.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다.", "다시 만들기", "취소"))
            {
                return;
            }

            Rebuild();
        }

        /// <summary>Batch: -executeMethod Multitask.EditorTools.ShootStagePrefabBuilder.Rebuild</summary>
        public static ShootStageView Rebuild()
        {
            FlightStagePrefabBuilder.EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            FlightStagePrefabBuilder.EnsureFolder("Assets/04.Sprites", "Common");

            Texture2D puff = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-puff.png", 64, 64, FlightStagePrefabBuilder.PuffAlpha);
            Texture2D shard = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-shard.png", 32, 32, ShardAlpha);
            Sprite whitePixel = FlightStagePrefabBuilder.EnsureSolidSprite($"{FlightStagePrefabBuilder.FxFolder}/common-white.png");
            Material spriteMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageSprite.mat", null);
            Material puffMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StagePuff.mat", puff);
            Material shardMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageShard.mat", shard);
            Material starMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageStar.mat");
            Material ringMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageRing.mat");
            if (starMaterial == null || ringMaterial == null)
            {
                // The star and ring textures and materials come from the catch stage; build it first when missing.
                CatchStagePrefabBuilder.Rebuild();
                starMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageStar.mat");
                ringMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageRing.mat");
            }

            Sprite turret = Load("turret-base");
            Sprite turretHit = Load("turret-base-hit");
            Sprite barrel = Load("turret-barrel");
            Sprite bolt = Load("bolt");
            Sprite[] meteors = { Load("meteor-1"), Load("meteor-2"), Load("meteor-3") };
            Sprite warning = FlightStagePrefabBuilder.LoadSprite(WarningSpritePath);

            ShootStageView stage = ShootStageView.BuildDefault(null, turret, turretHit, bolt, meteors[0], warning);
            GameObject root = stage.gameObject;
            try
            {
                stage.SpriteMaterial = spriteMaterial;
                stage.MeteorSprites = meteors;
                stage.BigMeteorSprite = Load("meteor-big");
                stage.Barrel.SetArt(barrel, Color.white);
                stage.Skyline.SetArt(Load("skyline"), Color.white);
                stage.Skyline.Stretch = true;
                stage.Nebula.sprite = Load("nebula");
                stage.Nebula.color = new Color(1f, 1f, 1f, 0.3f);
                stage.Planet.sprite = Load("planet");
                stage.Planet.color = new Color(1f, 1f, 1f, 0.8f);

                foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    renderer.sharedMaterial = spriteMaterial;
                    // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                    if (renderer.sprite != null && !AssetDatabase.Contains(renderer.sprite))
                    {
                        renderer.sprite = whitePixel;
                    }
                }

                // A plain box now has another sprite behind it; fit it to its size again.
                foreach (StageSprite sprite in root.GetComponentsInChildren<StageSprite>(true))
                {
                    sprite.Refit();
                }

                stage.StageCamera.backgroundColor = stage.Backdrop.color;

                stage.MuzzleFlash = FlightStagePrefabBuilder.CreateBurst("MuzzleFlash", root.transform, starMaterial, lifetime: 0.12f,
                    speed: new Vector2(0f, 0.05f), size: 0.34f, colorA: new Color(1f, 0.95f, 0.6f), colorB: Color.white, alpha: 1f,
                    spin: true, force: Vector2.zero);
                stage.MuzzleSmoke = FlightStagePrefabBuilder.CreateBurst("MuzzleSmoke", root.transform, puffMaterial, lifetime: 0.35f,
                    speed: new Vector2(0.1f, 0.35f), size: 0.13f, colorA: new Color(0.85f, 0.88f, 0.95f), colorB: new Color(0.6f, 0.65f, 0.75f), alpha: 0.5f,
                    spin: false, force: Vector2.zero);
                stage.MeteorTrail = FlightStagePrefabBuilder.CreateBurst("MeteorTrail", root.transform, puffMaterial, lifetime: 0.3f,
                    speed: new Vector2(0f, 0.1f), size: 0.16f, colorA: new Color(1f, 0.8f, 0.3f), colorB: new Color(1f, 0.4f, 0.15f), alpha: 0.9f,
                    spin: false, force: Vector2.zero);
                stage.MeteorTrail.GetComponent<ParticleSystemRenderer>().sortingOrder = 1;
                SetMaxParticles(stage.MeteorTrail, 160);
                stage.MeteorBreak = FlightStagePrefabBuilder.CreateBurst("MeteorBreak", root.transform, puffMaterial, lifetime: 0.45f,
                    speed: new Vector2(0.5f, 1.6f), size: 0.28f, colorA: new Color(1f, 0.85f, 0.3f), colorB: new Color(1f, 0.4f, 0.15f), alpha: 1f,
                    spin: false, force: Vector2.zero);
                stage.MeteorDebris = FlightStagePrefabBuilder.CreateBurst("MeteorDebris", root.transform, shardMaterial, lifetime: 0.7f,
                    speed: new Vector2(0.9f, 2.4f), size: 0.14f, colorA: new Color(0.55f, 0.4f, 0.32f), colorB: new Color(0.3f, 0.24f, 0.22f), alpha: 1f,
                    spin: true, force: new Vector2(0f, -2f));
                stage.MeteorSparks = FlightStagePrefabBuilder.CreateBurst("MeteorSparks", root.transform, starMaterial, lifetime: 0.4f,
                    speed: new Vector2(1f, 2.6f), size: 0.15f, colorA: new Color(1f, 0.9f, 0.4f), colorB: new Color(1f, 0.55f, 0.2f), alpha: 1f,
                    spin: true, force: new Vector2(0f, -1.2f));
                stage.ShockRing = FlightStagePrefabBuilder.CreateBurst("ShockRing", root.transform, ringMaterial, lifetime: 0.35f,
                    speed: new Vector2(0f, 0.02f), size: 0.5f, colorA: new Color(1f, 0.95f, 0.75f), colorB: Color.white, alpha: 0.9f,
                    spin: false, force: Vector2.zero);
                ParticleSystem.SizeOverLifetimeModule ringSize = stage.ShockRing.sizeOverLifetime;
                ringSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1.7f));
                stage.TurretHitBurst = FlightStagePrefabBuilder.CreateBurst("TurretHitBurst", root.transform, puffMaterial, lifetime: 0.5f,
                    speed: new Vector2(0.6f, 1.8f), size: 0.3f, colorA: new Color(1f, 0.55f, 0.25f), colorB: new Color(0.9f, 0.2f, 0.2f), alpha: 1f,
                    spin: false, force: Vector2.zero);
                stage.TurretSmoke = FlightStagePrefabBuilder.CreateBurst("TurretSmoke", root.transform, puffMaterial, lifetime: 0.8f,
                    speed: new Vector2(0.1f, 0.3f), size: 0.22f, colorA: new Color(0.35f, 0.35f, 0.4f), colorB: new Color(0.2f, 0.2f, 0.25f), alpha: 0.6f,
                    spin: false, force: new Vector2(0f, 0.3f));
                stage.GroundImpact = FlightStagePrefabBuilder.CreateBurst("GroundImpact", root.transform, puffMaterial, lifetime: 0.6f,
                    speed: new Vector2(0.6f, 2.2f), size: 0.34f, colorA: new Color(1f, 0.65f, 0.25f), colorB: new Color(0.55f, 0.35f, 0.25f), alpha: 1f,
                    spin: false, force: new Vector2(0f, -1f));
                SetMaxParticles(stage.GroundImpact, 80);
                stage.DeployPuff = FlightStagePrefabBuilder.CreateBurst("DeployPuff", root.transform, puffMaterial, lifetime: 0.4f,
                    speed: new Vector2(0.4f, 1.2f), size: 0.22f, colorA: new Color(0.5f, 0.9f, 1f), colorB: Color.white, alpha: 0.9f,
                    spin: false, force: Vector2.zero);
                stage.StarsFar = CreateStars("StarsFar", root.transform, starMaterial);
                stage.StarsNear = CreateStars("StarsNear", root.transform, starMaterial);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                {
                    throw new System.IO.IOException($"Could not save {PrefabPath}.");
                }

                ShootStageView savedView = saved.GetComponent<ShootStageView>();
                var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
                if (viewSet != null)
                {
                    // Shoot no longer uses the shared stage layout.
                    viewSet.RemoveStage(MinigameModuleKind.Shoot);
                    viewSet.SetShootStage(savedView);
                    EditorUtility.SetDirty(viewSet);
                }

                AssetDatabase.SaveAssets();
                return savedView;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Drifting stars. The module emits every star itself (position, speed, life, size), so the system only needs a
        /// material, no shape, and a fade in and out.
        /// </summary>
        private static ParticleSystem CreateStars(string name, Transform parent, Material material)
        {
            ParticleSystem system = FlightStagePrefabBuilder.CreateSystem(name, parent, material);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 10f;
            main.startSpeed = 0f;
            main.startSize = 0.04f;
            main.maxParticles = 260;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = false;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.06f), new GradientAlphaKey(1f, 0.9f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            system.GetComponent<ParticleSystemRenderer>().sortingOrder = -80;
            return system;
        }

        private static void SetMaxParticles(ParticleSystem system, int count)
        {
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = count;
        }

        /// <summary>A chip of rock: a narrow triangle, pointed at the top.</summary>
        private static float ShardAlpha(float x, float y)
        {
            float t = (y + 1f) * 0.5f;
            float halfWidth = (1f - t) * 0.85f;
            return Mathf.Clamp01((halfWidth - Mathf.Abs(x)) * 10f);
        }

        private static Sprite Load(string name)
        {
            string path = $"{SpriteFolder}/shoot-{name}.svg";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }
    }
}
