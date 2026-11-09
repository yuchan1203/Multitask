using System.Collections.Generic;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Dresses Assets/03.Prefabs/Minigames/Stage/JumpStage.prefab as a meadow run (blob runner, spikes, coin, grass tiles,
    /// hill layers, dust) from the pictures in Assets/04.Sprites/Jump/Platform, without rebuilding the rest of the prefab.
    /// Also sets the PNG import settings and slices the two blob sheets. Safe to run again.
    /// Batch: -executeMethod Multitask.EditorTools.JumpStageThemeSetup.Apply
    /// </summary>
    public static class JumpStageThemeSetup
    {
        private const string PrefabPath = "Assets/03.Prefabs/Minigames/Stage/JumpStage.prefab";
        private const string PlatformFolder = "Assets/04.Sprites/Jump/Platform";
        private const string DustPath = "Assets/04.Sprites/Jump/jump-dust.svg";
        private const int RunFrames = 18;
        private const int AirFrames = 2;
        private static readonly Color Sky = new Color32(0xC9, 0xEE, 0xFF, 0xFF);

        [MenuItem("Multitask/Stage/Apply Jump Meadow Theme")]
        public static void Apply()
        {
            ImportSingle("jump-coin.png");
            ImportSingle("jump-spike.png");
            ImportSingle("jump-grass.png", FilterMode.Bilinear, TextureWrapMode.Repeat);
            ImportSingle("jump-hills-back.png");
            ImportSingle("jump-hills-mid.png");
            ImportSingle("jump-hills-front.png");
            Sprite[] run = ImportSheet("jump-blob-run.png", RunFrames);
            Sprite[] air = ImportSheet("jump-blob-air.png", AirFrames);

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var stage = root.GetComponent<MinigameStageLayout>();
                Material material = stage.SpriteMaterial;

                var poses = new List<Sprite>(run);
                poses.AddRange(air);
                stage.Player.SetArt(run[0], Color.white);
                stage.PlayerHitSprite = null;
                stage.PlayerSprites = poses.ToArray();

                stage.SpawnTemplate.name = "JumpObstacleTemplate";
                stage.SpawnTemplate.SetArt(Load("jump-spike.png"), Color.white);
                // Behind the ground tiles (-10) and in front of the hills (-70), so a spike grows out of the grass.
                stage.SpawnTemplate.Renderer.sortingOrder = -20;

                stage.Backdrop.color = Sky;
                stage.StageCamera.backgroundColor = Sky;

                RemoveChild(root, "Stands");
                RemoveChild(root, "TrackMarkTemplate");

                stage.Ground = Ensure(stage, stage.Ground, "Ground", Load("jump-grass.png"), new Vector2(56f, 56f), -10, Color.white, material);
                stage.Ground.gameObject.SetActive(false);

                stage.CoinTemplate = Ensure(stage, stage.CoinTemplate, "CoinTemplate", Load("jump-coin.png"), new Vector2(28f, 28f), 2, Color.white, material);
                stage.CoinTemplate.gameObject.SetActive(false);

                stage.DustTemplate = Ensure(stage, stage.DustTemplate, "DustTemplate", AssetDatabase.LoadAssetAtPath<Sprite>(DustPath),
                    new Vector2(14f, 14f), 4, Color.white, material);
                stage.DustTemplate.gameObject.SetActive(false);

                string[] layerFiles = { "jump-hills-back.png", "jump-hills-mid.png", "jump-hills-front.png" };
                string[] layerNames = { "HillsBack", "HillsMid", "HillsFront" };
                var layers = new StageSprite[layerFiles.Length];
                for (int index = 0; index < layers.Length; index++)
                {
                    layers[index] = Ensure(stage, FindChild(root, layerNames[index]), layerNames[index], Load(layerFiles[index]),
                        new Vector2(560f, 315f), -90 + index * 10, Color.white, material);
                }

                stage.ParallaxLayers = layers;
                stage.ParallaxSpeedScale = new[] { 0.08f, 0.2f, 0.4f };

                foreach (StageSprite sprite in root.GetComponentsInChildren<StageSprite>(true))
                {
                    sprite.Refit();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
        }

        private static StageSprite Ensure(MinigameStageLayout stage, StageSprite existing, string name, Sprite sprite, Vector2 size, int order,
            Color color, Material material)
        {
            StageSprite item = existing != null ? existing : StageSprite.Create(name, stage.transform, sprite, size, order, color);
            item.name = name;
            item.SetArt(sprite, color);
            item.Stretch = false;
            item.SizePx = size;
            item.Renderer.color = color;
            item.Renderer.sortingOrder = order;
            item.Renderer.sharedMaterial = material;
            item.gameObject.SetActive(true);
            return item;
        }

        private static StageSprite FindChild(GameObject root, string name)
        {
            foreach (StageSprite sprite in root.GetComponentsInChildren<StageSprite>(true))
            {
                if (sprite.name == name)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static void RemoveChild(GameObject root, string name)
        {
            StageSprite child = FindChild(root, name);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static Sprite Load(string file)
        {
            string path = $"{PlatformFolder}/{file}";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new System.IO.FileNotFoundException($"Sprite not found: {path}");
            }

            return sprite;
        }

        private static TextureImporter Configure(string file, FilterMode filter, TextureWrapMode wrap)
        {
            string path = $"{PlatformFolder}/{file}";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = filter;
            importer.wrapMode = wrap;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 8192;
            return importer;
        }

        private static void ImportSingle(string file, FilterMode filter = FilterMode.Bilinear, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            TextureImporter importer = Configure(file, filter, wrap);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        private static Sprite[] ImportSheet(string file, int frames)
        {
            TextureImporter importer = Configure(file, FilterMode.Bilinear, TextureWrapMode.Clamp);
            string path = $"{PlatformFolder}/{file}";
            // The imported texture may still be at an older size limit; the cell grid is the file's own size.
            var source = new Texture2D(2, 2);
            source.LoadImage(System.IO.File.ReadAllBytes(path));
            int cellWidth = source.width / frames;
            int sourceHeight = source.height;
            Object.DestroyImmediate(source);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            var sheet = new SpriteMetaData[frames];
            for (int index = 0; index < frames; index++)
            {
                sheet[index] = new SpriteMetaData
                {
                    name = $"{System.IO.Path.GetFileNameWithoutExtension(file)}_{index:00}",
                    rect = new Rect(index * cellWidth, 0f, cellWidth, sourceHeight),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

#pragma warning disable CS0618
            importer.spritesheet = sheet;
#pragma warning restore CS0618
            importer.SaveAndReimport();

            var result = new List<Sprite>();
            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    result.Add(sprite);
                }
            }

            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result.ToArray();
        }
    }
}
