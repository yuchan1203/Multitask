using System.Linq;
using Multitask.Gameplay;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds Assets/03.Prefabs/Minigames/Stage/CatchStage.prefab: the world stage the catch family is shown on, with
    /// the 40 fruits of Assets/04.Sprites/Catch/catch-fruits.png. After generation the prefab is the source of truth;
    /// regenerating it overwrites manual edits.
    /// </summary>
    public static class CatchStagePrefabBuilder
    {
        public const string PrefabPath = FlightStagePrefabBuilder.StageFolder + "/CatchStage.prefab";
        public const string FruitSheetPath = "Assets/04.Sprites/Catch/catch-fruits.png";

        // The 40 fruits of the sheet (left, top, right, bottom; pixels from the top-left), row by row. Found once by
        // outlining every fruit on the sheet, so the faint stock-photo watermark between them is left out.
        private static readonly int[][] FruitRects =
        {
            new[] { 17, 14, 69, 76 }, new[] { 96, 25, 137, 74 }, new[] { 165, 25, 206, 74 }, new[] { 234, 24, 266, 76 },
            new[] { 298, 27, 346, 73 }, new[] { 368, 27, 415, 73 }, new[] { 439, 33, 486, 71 }, new[] { 512, 23, 547, 74 },
            new[] { 27, 105, 71, 154 }, new[] { 96, 107, 137, 154 }, new[] { 165, 107, 204, 154 }, new[] { 230, 108, 269, 154 },
            new[] { 296, 101, 343, 152 }, new[] { 367, 116, 412, 154 }, new[] { 439, 111, 485, 155 }, new[] { 508, 112, 550, 157 },
            new[] { 26, 195, 71, 239 }, new[] { 101, 191, 132, 238 }, new[] { 161, 195, 208, 238 }, new[] { 234, 182, 264, 241 },
            new[] { 297, 187, 339, 243 }, new[] { 365, 200, 413, 241 }, new[] { 437, 196, 487, 239 }, new[] { 506, 198, 551, 239 },
            new[] { 19, 281, 81, 319 }, new[] { 99, 271, 134, 323 }, new[] { 165, 276, 201, 323 }, new[] { 229, 282, 271, 323 },
            new[] { 292, 277, 342, 324 }, new[] { 361, 281, 416, 323 }, new[] { 441, 279, 478, 325 }, new[] { 508, 271, 548, 327 },
            new[] { 28, 356, 69, 405 }, new[] { 98, 362, 135, 405 }, new[] { 161, 361, 202, 407 }, new[] { 225, 364, 273, 403 },
            new[] { 296, 364, 342, 403 }, new[] { 365, 367, 417, 403 }, new[] { 436, 364, 484, 404 }, new[] { 503, 358, 554, 403 }
        };

        [MenuItem("Multitask/Stage/Rebuild Catch Stage Prefab")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("받기 무대 프리팹 다시 만들기",
                    "CatchStage.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다.", "다시 만들기", "취소"))
            {
                return;
            }

            Rebuild();
        }

        /// <summary>Batch: -executeMethod Multitask.EditorTools.CatchStagePrefabBuilder.Rebuild</summary>
        public static CatchStageView Rebuild()
        {
            FlightStagePrefabBuilder.EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            FlightStagePrefabBuilder.EnsureFolder("Assets/04.Sprites", "Common");

            Sprite[] fruits = SliceFruits();
            Texture2D puff = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-puff.png", 64, 64, FlightStagePrefabBuilder.PuffAlpha);
            Sprite whitePixel = FlightStagePrefabBuilder.EnsureSolidSprite($"{FlightStagePrefabBuilder.FxFolder}/common-white.png");
            Material spriteMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageSprite.mat", null);
            Material puffMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StagePuff.mat", puff);
            Texture2D star = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-star.png", 64, 64, StarAlpha);
            Texture2D ring = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-ring.png", 96, 96, RingAlpha);
            Material starMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageStar.mat", star);
            Material ringMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageRing.mat", ring);

            Sprite bowl = FlightStagePrefabBuilder.LoadSprite("Assets/04.Sprites/Catch/catch-player.svg");
            CatchStageView stage = CatchStageView.BuildDefault(null, bowl);
            GameObject root = stage.gameObject;
            try
            {
                stage.Fruits = fruits;
                stage.SpriteMaterial = spriteMaterial;
                // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                stage.Backdrop.sprite = whitePixel;
                stage.Backdrop.sharedMaterial = spriteMaterial;
                stage.Catcher.sharedMaterial = spriteMaterial;
                stage.FruitTemplate.sharedMaterial = spriteMaterial;
                stage.FruitTemplate.sprite = fruits.Length > 0 ? fruits[0] : null;
                stage.StageCamera.backgroundColor = stage.Backdrop.color;

                stage.CatchSparkle = FlightStagePrefabBuilder.CreateBurst("CatchSparkle", root.transform, starMaterial, lifetime: 0.6f,
                    speed: new Vector2(0.9f, 2.2f), size: 0.42f, colorA: new Color(1f, 0.6f, 0.1f), colorB: new Color(1f, 0.82f, 0.2f), alpha: 1f,
                    spin: true, force: new Vector2(0f, 0.4f));
                stage.CatchRing = CreateRing("CatchRing", root.transform, ringMaterial);
                stage.MissSplat = FlightStagePrefabBuilder.CreateBurst("MissSplat", root.transform, puffMaterial, lifetime: 0.5f,
                    speed: new Vector2(0.3f, 1.0f), size: 0.13f, colorA: new Color(1f, 0.45f, 0.3f), colorB: new Color(1f, 0.75f, 0.25f), alpha: 0.95f,
                    spin: false, force: new Vector2(0f, -1.2f));

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                CatchStageView savedView = saved.GetComponent<CatchStageView>();
                var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
                if (viewSet != null)
                {
                    viewSet.SetCatchStage(savedView);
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

        // A four-pointed star: bright in the middle, thin along both axes.
        private static float StarAlpha(float x, float y)
        {
            float shape = Mathf.Pow(Mathf.Abs(x), 0.8f) + Mathf.Pow(Mathf.Abs(y), 0.8f);
            return Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, shape));
        }

        // A thin soft ring at three quarters of the radius.
        private static float RingAlpha(float x, float y)
        {
            float distance = Mathf.Sqrt(x * x + y * y);
            float offset = (distance - 0.72f) / 0.12f;
            return Mathf.Exp(-offset * offset);
        }

        /// <summary>One ring that blooms out from where the fruit landed and fades.</summary>
        private static ParticleSystem CreateRing(string name, Transform parent, Material material)
        {
            ParticleSystem system = FlightStagePrefabBuilder.CreateSystem(name, parent, material);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.4f;
            main.startSpeed = 0f;
            main.startSize = 0.5f;
            main.startColor = new Color(1f, 0.68f, 0.15f, 0.95f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1.7f));
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            return system;
        }

        /// <summary>Cuts catch-fruits.png into the 40 sprites (fruit01..fruit40, pivot in the centre) and returns them in order.</summary>
        public static Sprite[] SliceFruits()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(FruitSheetPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(FruitSheetPath);
            int sheetHeight = texture.height;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = new SpriteRect[FruitRects.Length];
            for (int index = 0; index < FruitRects.Length; index++)
            {
                int[] box = FruitRects[index];
                const int pad = 1;
                rects[index] = new SpriteRect
                {
                    name = $"fruit{index + 1:00}",
                    rect = new Rect(box[0] - pad, sheetHeight - box[3] - pad, box[2] - box[0] + 2 * pad, box[3] - box[1] + 2 * pad),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate()
                };
            }

            provider.SetSpriteRects(rects);
            provider.Apply();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(FruitSheetPath).OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
        }
    }
}
