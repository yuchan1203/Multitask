using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds Assets/03.Prefabs/Minigames/Stage/BalanceStage.prefab: the world stage the balance family is shown on,
    /// with the bar, the ball in its rig and the particle systems. After generation the prefab is the source of truth;
    /// regenerating it overwrites manual edits (including the MotionScale tuned in the inspector).
    /// </summary>
    public static class BalanceStagePrefabBuilder
    {
        public const string PrefabPath = FlightStagePrefabBuilder.StageFolder + "/BalanceStage.prefab";
        private const string SpriteLibraryPath = "Assets/07.Datas/Visuals/SpriteLibrary.asset";

        [MenuItem("Multitask/Stage/Rebuild Balance Stage Prefab")]
        public static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("균형 무대 프리팹 다시 만들기",
                    "BalanceStage.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용(MotionScale 포함)은 사라집니다.", "다시 만들기", "취소"))
            {
                return;
            }

            Rebuild();
        }

        /// <summary>Batch: -executeMethod Multitask.EditorTools.BalanceStagePrefabBuilder.Rebuild</summary>
        public static BalanceStageView Rebuild()
        {
            FlightStagePrefabBuilder.EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            FlightStagePrefabBuilder.EnsureFolder("Assets/04.Sprites", "Common");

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

            BalanceStageView stage = BalanceStageView.BuildDefault(null, library?.BalanceBar, library?.BalanceBall);
            GameObject root = stage.gameObject;
            try
            {
                stage.SpriteMaterial = spriteMaterial;
                stage.Backdrop.sprite = whitePixel;
                stage.Backdrop.sharedMaterial = spriteMaterial;
                stage.Bar.sharedMaterial = spriteMaterial;
                stage.Ball.sharedMaterial = spriteMaterial;
                stage.StageCamera.backgroundColor = stage.Backdrop.color;

                stage.RollDust = FlightStagePrefabBuilder.CreateBurst("RollDust", root.transform, puffMaterial, lifetime: 0.45f,
                    speed: new Vector2(0.15f, 0.5f), size: 0.16f, colorA: new Color(0.95f, 0.95f, 0.9f), colorB: new Color(0.8f, 0.9f, 0.85f), alpha: 0.7f,
                    spin: false, force: new Vector2(0f, 0.25f));
                stage.FallBurst = FlightStagePrefabBuilder.CreateBurst("FallBurst", root.transform, puffMaterial, lifetime: 0.55f,
                    speed: new Vector2(0.8f, 2.0f), size: 0.2f, colorA: new Color(1f, 0.55f, 0.35f), colorB: new Color(0.95f, 0.25f, 0.25f), alpha: 1f,
                    spin: false, force: new Vector2(0f, -1.6f));
                stage.RespawnPuff = FlightStagePrefabBuilder.CreateBurst("RespawnPuff", root.transform, puffMaterial, lifetime: 0.4f,
                    speed: new Vector2(0.3f, 0.9f), size: 0.2f, colorA: new Color(0.55f, 0.85f, 0.8f), colorB: Color.white, alpha: 0.9f,
                    spin: false, force: Vector2.zero);
                stage.StableSparkle = FlightStagePrefabBuilder.CreateBurst("StableSparkle", root.transform, starMaterial, lifetime: 0.6f,
                    speed: new Vector2(0.4f, 1.2f), size: 0.3f, colorA: new Color(1f, 0.82f, 0.2f), colorB: new Color(0.45f, 0.85f, 0.75f), alpha: 1f,
                    spin: true, force: new Vector2(0f, 0.3f));

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                BalanceStageView savedView = saved.GetComponent<BalanceStageView>();
                var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
                if (viewSet != null)
                {
                    viewSet.SetBalanceStage(savedView);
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
    }
}
