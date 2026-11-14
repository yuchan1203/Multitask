using System.IO;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Dresses Assets/03.Prefabs/Minigames/Stage/DodgeStage.prefab as a road with a chicken crossing it: asphalt
    /// backdrop, and the pictures the module draws the road, pavements, feathers, bonks and wind with. The chicken, car,
    /// truck and headlight pictures keep their files (and GUIDs), so the prefab already points at the new art.
    /// Saving over the same path keeps the prefab GUID, so the minigame view set link stays. Safe to run again.
    /// Run it again after ArcadeStagePrefabBuilder.RebuildAll, which rebuilds the prefab from the code default.
    /// Batch: -executeMethod Multitask.EditorTools.DodgeStageThemeSetup.Apply
    /// </summary>
    public static class DodgeStageThemeSetup
    {
        private const string Folder = "Assets/04.Sprites/Dodge";

        /// <summary>The dark asphalt the road is made of; the road picture lies over it.</summary>
        public static readonly Color Asphalt = new Color32(0x4A, 0x4F, 0x5A, 0xFF);

        private static string PrefabPath => ArcadeStagePrefabBuilder.PrefabPath(MinigameModuleKind.Dodge);

        [MenuItem("Multitask/Stage/Apply Dodge Road Theme")]
        public static void Apply()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var stage = root.GetComponent<DodgeStageLayout>();
                if (stage == null)
                {
                    throw new InvalidDataException($"{PrefabPath} has no DodgeStageLayout.");
                }

                stage.PlayerHitSprite = Load("dodge-player-hit.svg");
                stage.RoadSprite = Load("dodge-road.svg");
                stage.SidewalkSprite = Load("dodge-sidewalk.svg");
                stage.FeatherSprite = Load("dodge-feather.svg");
                stage.SparkSprite = Load("dodge-spark.svg");
                stage.GustSprite = Load("dodge-gust.svg");
                stage.Backdrop.color = Asphalt;
                stage.StageCamera.backgroundColor = Asphalt;

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                {
                    throw new IOException($"Could not save {PrefabPath}.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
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
