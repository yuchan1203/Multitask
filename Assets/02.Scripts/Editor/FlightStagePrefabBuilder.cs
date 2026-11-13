using System.IO;
using System.Linq;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds Assets/03.Prefabs/Minigames/Stage/FlightStage.prefab: the world stage the flight family is shown on.
    /// Textures, materials and particle systems are generated once; after that the prefab is the source of truth and
    /// regenerating it overwrites manual edits.
    /// </summary>
    public static class FlightStagePrefabBuilder
    {
        public const string StageFolder = "Assets/03.Prefabs/Minigames/Stage";
        public const string FxFolder = "Assets/04.Sprites/Common";
        public const string PrefabPath = StageFolder + "/FlightStage.prefab";
        private const string SpriteShader = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        [MenuItem("Multitask/Stage/Rebuild Flight Stage Prefab")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("날기 무대 프리팹 다시 만들기",
                    "FlightStage.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다.", "다시 만들기", "취소"))
            {
                return;
            }

            Rebuild();
        }

        /// <summary>Batch: -executeMethod Multitask.EditorTools.FlightStagePrefabBuilder.Rebuild</summary>
        public static FlightStageView Rebuild()
        {
            EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            EnsureFolder("Assets/04.Sprites", "Common");

            Texture2D puff = EnsureTexture($"{FxFolder}/common-puff.png", 64, 64, PuffAlpha);
            Texture2D feather = EnsureTexture($"{FxFolder}/common-feather.png", 24, 64, FeatherAlpha);
            Sprite whitePixel = EnsureSolidSprite($"{FxFolder}/common-white.png");
            Material spriteMaterial = EnsureMaterial($"{StageFolder}/StageSprite.mat", null);
            Material puffMaterial = EnsureMaterial($"{StageFolder}/StagePuff.mat", puff);
            Material featherMaterial = EnsureMaterial($"{StageFolder}/StageFeather.mat", feather);

            FlightStageView stage = FlightStageView.BuildDefault(null, LoadSprite("Assets/04.Sprites/Flight/flight-bird.png"),
                LoadSprite("Assets/04.Sprites/Flight/flight-airplane.png"), LoadSprite("Assets/04.Sprites/Flight/flight-warning.svg"));
            GameObject root = stage.gameObject;
            try
            {
                stage.Clouds = UiPrefabBuilder.LoadFlightClouds();
                stage.SpriteMaterial = spriteMaterial;
                // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                stage.Sky.sprite = whitePixel;
                stage.Sky.sharedMaterial = spriteMaterial;
                stage.Bird.sharedMaterial = spriteMaterial;
                stage.PlaneTemplate.sharedMaterial = spriteMaterial;
                stage.StageCamera.backgroundColor = new Color32(0x94, 0xD4, 0xFF, 0xFF);

                stage.FlapPuffs = CreateBurst("FlapPuffs", root.transform, puffMaterial, lifetime: 0.35f, speed: new Vector2(0.2f, 0.6f),
                    size: 0.1f, colorA: Color.white, colorB: Color.white, alpha: 0.8f, spin: false, force: new Vector2(-1.2f, -0.5f));
                stage.FeatherBurst = CreateBurst("FeatherBurst", root.transform, featherMaterial, lifetime: 0.65f, speed: new Vector2(0.5f, 1.5f),
                    size: 0.16f, colorA: new Color(0.55f, 0.82f, 1f), colorB: Color.white, alpha: 1f, spin: true, force: new Vector2(0f, -0.6f));
                CreateContrail(stage.PlaneTemplate.transform, puffMaterial);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                FlightStageView savedView = saved.GetComponent<FlightStageView>();
                LinkIntoViewSet(savedView);
                AssetDatabase.SaveAssets();
                return savedView;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void LinkIntoViewSet(FlightStageView stage)
        {
            var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
            if (viewSet == null)
            {
                return;
            }

            viewSet.SetFlightStage(stage);
            EditorUtility.SetDirty(viewSet);
        }

        // ---- Particles -------------------------------------------------------------------------------------

        internal static ParticleSystem CreateBurst(string name, Transform parent, Material material, float lifetime, Vector2 speed,
            float size, Color colorA, Color colorB, float alpha, bool spin, Vector2 force)
        {
            ParticleSystem system = CreateSystem(name, parent, material);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            colorA.a = colorB.a = alpha;
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            if (spin)
            {
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            }

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.03f;
            ParticleSystem.ForceOverLifetimeModule forces = system.forceOverLifetime;
            forces.enabled = true;
            forces.space = ParticleSystemSimulationSpace.World;
            forces.x = force.x;
            forces.y = force.y;
            forces.z = 0f;
            return system;
        }

        private static void CreateContrail(Transform plane, Material material)
        {
            ParticleSystem system = CreateSystem("Contrail", plane, material);
            // The tail of the airplane sprite (its right edge) in sprite units.
            Sprite sprite = plane.GetComponent<SpriteRenderer>().sprite;
            float tail = sprite != null ? sprite.rect.width / sprite.pixelsPerUnit * 0.42f : 1.2f;
            system.transform.localPosition = new Vector3(tail, 0f, 0f);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = 0.09f;
            main.startColor = new Color(1f, 1f, 1f, 0.55f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 14f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            // Only the airplane's own motion should spread the trail, so keep it in world space.
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            // Idle until the airplane flies; the module starts and stops it.
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        internal static ParticleSystem CreateSystem(string name, Transform parent, Material material)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var system = go.GetComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;
            main.maxParticles = 40;
            main.gravityModifier = 0f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 5;
            return system;
        }

        // ---- Generated assets ------------------------------------------------------------------------------

        internal static float PuffAlpha(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1f - Mathf.SmoothStep(0.2f, 1f, distance));
        }

        internal static float FeatherAlpha(float x, float y)
        {
            // A leaf: widest in the middle, pointed at both ends, in [-1, 1] on both axes.
            float width = 1f - Mathf.Abs(y);
            width *= width;
            return Mathf.Clamp01(1f - Mathf.SmoothStep(0.6f, 1f, Mathf.Abs(x) / Mathf.Max(width, 0.05f)));
        }

        internal static Texture2D EnsureTexture(string path, int width, int height, System.Func<float, float, float> alpha)
        {
            if (!File.Exists(path))
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float nx = (x + 0.5f) / width * 2f - 1f;
                        float ny = (y + 0.5f) / height * 2f - 1f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(nx, ny)));
                    }
                }

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static Sprite EnsureSolidSprite(string path)
        {
            if (!File.Exists(path))
            {
                var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                for (int y = 0; y < 4; y++)
                {
                    for (int x = 0; x < 4; x++)
                    {
                        texture.SetPixel(x, y, Color.white);
                    }
                }

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static Material EnsureMaterial(string path, Texture2D texture)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find(SpriteShader) ?? Shader.Find("Sprites/Default");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (texture != null)
            {
                material.mainTexture = texture;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        internal static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
