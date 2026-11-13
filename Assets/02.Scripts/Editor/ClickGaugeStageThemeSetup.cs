using System.IO;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Rebuilds Assets/03.Prefabs/Minigames/Stage/ClickGaugeStage.prefab as the campfire at night (bellows, three flame
    /// layers, hearth, forest, warm glow, darkness, vignette, stars, embers, smoke, wind) from the pictures in
    /// Assets/04.Sprites/ClickGauge. The two soft textures (glow, vignette) are generated once. Saving over the same path
    /// keeps the prefab GUID, so the minigame view set link stays. Safe to run again; manual prefab edits are replaced.
    /// Batch: -executeMethod Multitask.EditorTools.ClickGaugeStageThemeSetup.Apply
    /// </summary>
    public static class ClickGaugeStageThemeSetup
    {
        private const string Folder = "Assets/04.Sprites/ClickGauge";
        private static string PrefabPath => ArcadeStagePrefabBuilder.PrefabPath(Data.MinigameModuleKind.ClickGauge);

        [MenuItem("Multitask/Stage/Apply Click Campfire Theme")]
        public static void Apply()
        {
            Sprite glow = EnsureSoftSprite($"{Folder}/click-glow.png", 128, GlowAlpha);
            Sprite vignette = EnsureSoftSprite($"{Folder}/click-vignette.png", 128, VignetteAlpha);
            Sprite whitePixel = FlightStagePrefabBuilder.EnsureSolidSprite($"{FlightStagePrefabBuilder.FxFolder}/common-white.png");
            Material material = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageSprite.mat", null);

            var art = new ClickGaugeStageLayout.Art
            {
                Bellows = Load("click-bellows.svg"),
                Flame = Load("click-flame.svg"),
                Hearth = Load("click-hearth.svg"),
                Forest = Load("click-forest.svg"),
                Wind = Load("click-wind.svg"),
                Glow = glow,
                Star = glow,
                Puff = glow,
                Vignette = vignette
            };

            ClickGaugeStageLayout stage = ClickGaugeStageLayout.BuildDefault(null, art);
            try
            {
                stage.SpriteMaterial = material;
                foreach (SpriteRenderer renderer in stage.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    renderer.sharedMaterial = material;
                    // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                    if (renderer.sprite != null && !AssetDatabase.Contains(renderer.sprite))
                    {
                        renderer.sprite = whitePixel;
                    }
                }

                foreach (StageSprite sprite in stage.GetComponentsInChildren<StageSprite>(true))
                {
                    sprite.Refit();
                }

                stage.StageCamera.backgroundColor = ClickGaugeStageLayout.NightSky;
                stage.DisplayMaterial = EnsureDisplayMaterial();
                PrefabUtility.SaveAsPrefabAsset(stage.gameObject, PrefabPath, out bool success);
                if (!success)
                {
                    throw new IOException($"Could not save {PrefabPath}.");
                }
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>The opaque slot material (StageOpaqueUi.shader); referenced from the prefab so builds keep the shader.</summary>
        private static Material EnsureDisplayMaterial()
        {
            string path = $"{FlightStagePrefabBuilder.StageFolder}/StageOpaque.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = AssetDatabase.LoadAssetAtPath<Shader>($"{FlightStagePrefabBuilder.StageFolder}/StageOpaqueUi.shader");
                if (shader == null)
                {
                    throw new FileNotFoundException("StageOpaqueUi.shader is missing.");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        /// <summary>A soft round light: full in the middle, fading to nothing at the edge.</summary>
        internal static float GlowAlpha(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            return Mathf.Pow(Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, distance)), 1.6f);
        }

        /// <summary>Dark edges with a clear middle; stretched over the slot it becomes an oval.</summary>
        internal static float VignetteAlpha(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            return Mathf.SmoothStep(0.45f, 1.35f, distance);
        }

        private static Sprite EnsureSoftSprite(string path, int size, System.Func<float, float, float> alpha)
        {
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x + 0.5f) / size * 2f - 1f;
                        float ny = (y + 0.5f) / size * 2f - 1f;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(nx, ny)));
                    }
                }

                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
                || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite Load(string file)
        {
            string path = $"{Folder}/{file}";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Sprite sprite = FlightStagePrefabBuilder.LoadSprite(path);
            if (sprite == null)
            {
                throw new FileNotFoundException($"Sprite not found: {path}");
            }

            return sprite;
        }
    }
}
