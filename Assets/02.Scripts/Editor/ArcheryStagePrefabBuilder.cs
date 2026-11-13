using System.Linq;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds Assets/03.Prefabs/Minigames/Stage/ArcheryStage.prefab: the world stage the archery family is shown on,
    /// with the bow's four draw pictures, the round target picture (archery-target-rings.svg) and the particle systems. After
    /// generation the prefab is the source of truth; regenerating it overwrites manual edits.
    /// </summary>
    public static class ArcheryStagePrefabBuilder
    {
        public const string PrefabPath = FlightStagePrefabBuilder.StageFolder + "/ArcheryStage.prefab";
        public const string TargetSpritePath = "Assets/04.Sprites/Archery/archery-target-rings.svg";
        private const string SpriteLibraryPath = "Assets/07.Datas/Visuals/SpriteLibrary.asset";

        [MenuItem("Multitask/Stage/Rebuild Archery Stage Prefab")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("양궁 무대 프리팹 다시 만들기",
                    "ArcheryStage.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다.", "다시 만들기", "취소"))
            {
                return;
            }

            Rebuild();
        }

        /// <summary>Batch: -executeMethod Multitask.EditorTools.ArcheryStagePrefabBuilder.Rebuild</summary>
        public static ArcheryStageView Rebuild()
        {
            FlightStagePrefabBuilder.EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            FlightStagePrefabBuilder.EnsureFolder("Assets/04.Sprites", "Common");

            Sprite target = EnsureTargetSprite();
            var library = AssetDatabase.LoadAssetAtPath<GameSpriteLibrary>(SpriteLibraryPath);
            Texture2D puff = FlightStagePrefabBuilder.EnsureTexture($"{FlightStagePrefabBuilder.FxFolder}/common-puff.png", 64, 64, FlightStagePrefabBuilder.PuffAlpha);
            Sprite whitePixel = FlightStagePrefabBuilder.EnsureSolidSprite($"{FlightStagePrefabBuilder.FxFolder}/common-white.png");
            Material spriteMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageSprite.mat", null);
            Material puffMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StagePuff.mat", puff);
            Material starMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageStar.mat");
            if (starMaterial == null)
            {
                // The star texture and material come from the catch stage; build it first when missing.
                CatchStagePrefabBuilder.Rebuild();
                starMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{FlightStagePrefabBuilder.StageFolder}/StageStar.mat");
            }

            ArcheryStageView stage = ArcheryStageView.BuildDefault(null, library?.ArcheryBow, library?.ArcheryArrow, target);
            GameObject root = stage.gameObject;
            try
            {
                stage.BowSprites = library != null ? library.ArcheryBows : System.Array.Empty<Sprite>();
                stage.SpriteMaterial = spriteMaterial;
                // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                stage.Backdrop.sprite = whitePixel;
                stage.Backdrop.sharedMaterial = spriteMaterial;
                stage.Bow.sharedMaterial = spriteMaterial;
                stage.Arrow.sharedMaterial = spriteMaterial;
                stage.TargetTemplate.sharedMaterial = spriteMaterial;
                stage.ChargeBack.sprite = whitePixel;
                stage.ChargeBack.sharedMaterial = spriteMaterial;
                stage.ChargeFill.sprite = whitePixel;
                stage.ChargeFill.sharedMaterial = spriteMaterial;
                stage.StageCamera.backgroundColor = stage.Backdrop.color;
                ArcheryStageView.SizeBar(stage.ChargeBack.transform, stage.ChargeBarSizePx);
                ArcheryStageView.SizeBar(stage.ChargeFill.transform, stage.ChargeBarSizePx);

                stage.ArrowTrail = CreateTrail(stage.Arrow.transform, puffMaterial);
                stage.HitBurst = FlightStagePrefabBuilder.CreateBurst("HitBurst", root.transform, puffMaterial, lifetime: 0.4f,
                    speed: new Vector2(0.6f, 1.8f), size: 0.13f, colorA: new Color(1f, 0.55f, 0.2f), colorB: new Color(0.95f, 0.2f, 0.2f), alpha: 1f,
                    spin: false, force: new Vector2(0f, -1.4f));
                stage.BullseyeBurst = FlightStagePrefabBuilder.CreateBurst("BullseyeBurst", root.transform, starMaterial, lifetime: 0.7f,
                    speed: new Vector2(1.0f, 2.8f), size: 0.5f, colorA: new Color(1f, 0.75f, 0.1f), colorB: new Color(1f, 0.55f, 0.1f), alpha: 1f,
                    spin: true, force: new Vector2(0f, -0.6f));
                stage.RespawnPuff = FlightStagePrefabBuilder.CreateBurst("RespawnPuff", root.transform, puffMaterial, lifetime: 0.35f,
                    speed: new Vector2(0.3f, 0.9f), size: 0.18f, colorA: new Color(0.55f, 0.8f, 0.55f), colorB: new Color(0.85f, 0.95f, 0.7f), alpha: 0.85f,
                    spin: false, force: Vector2.zero);
                stage.ChargeSparkle = FlightStagePrefabBuilder.CreateBurst("ChargeSparkle", root.transform, starMaterial, lifetime: 0.4f,
                    speed: new Vector2(0.4f, 1.0f), size: 0.28f, colorA: new Color(1f, 0.82f, 0.2f), colorB: new Color(1f, 0.6f, 0.15f), alpha: 1f,
                    spin: true, force: Vector2.zero);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                ArcheryStageView savedView = saved.GetComponent<ArcheryStageView>();
                var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
                if (viewSet != null)
                {
                    viewSet.SetArcheryStage(savedView);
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

        /// <summary>Speed lines behind the flying arrow; idle until the module plays it.</summary>
        private static ParticleSystem CreateTrail(Transform arrow, Material material)
        {
            ParticleSystem system = FlightStagePrefabBuilder.CreateSystem("ArrowTrail", arrow, material);
            // The arrow picture points up, so its tail is at the bottom of its local space.
            Sprite sprite = arrow.GetComponent<SpriteRenderer>().sprite;
            float tail = sprite != null ? -sprite.rect.height / sprite.pixelsPerUnit * 0.45f : -0.5f;
            system.transform.localPosition = new Vector3(0f, tail, 0f);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.25f;
            main.startSpeed = 0f;
            main.startSize = 0.09f;
            main.startColor = new Color(1f, 1f, 1f, 0.55f);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 50f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        /// <summary>The target is a vector redraw of the original picture: four plain rings, no marks in the middle.</summary>
        private static Sprite EnsureTargetSprite()
        {
            AssetDatabase.ImportAsset(TargetSpritePath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Sprite>(TargetSpritePath)
                ?? AssetDatabase.LoadAllAssetsAtPath(TargetSpritePath).OfType<Sprite>().FirstOrDefault();
        }
    }
}
