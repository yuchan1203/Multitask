using System.IO;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Dresses Assets/03.Prefabs/Minigames/Stage/LaneDodgeStage.prefab as a castle hall: stone backdrop, the loophole
    /// warning, and the pictures the module draws the floor, walls, dust, sparks and wind with. The board, player, hit
    /// and arrow pictures keep their files (and GUIDs), so the prefab already points at the new art.
    /// Saving over the same path keeps the prefab GUID, so the minigame view set link stays. Safe to run again.
    /// Run it again after ArcadeStagePrefabBuilder.RebuildAll, which rebuilds the prefab from the code default.
    /// Batch: -executeMethod Multitask.EditorTools.LaneDodgeStageThemeSetup.Apply
    /// </summary>
    public static class LaneDodgeStageThemeSetup
    {
        private const string Folder = "Assets/04.Sprites/LaneDodge";

        /// <summary>The dark stone the hall floor is made of; the floor picture lies over it.</summary>
        public static readonly Color Stone = new Color32(0x5B, 0x60, 0x72, 0xFF);

        private static string PrefabPath => ArcadeStagePrefabBuilder.PrefabPath(MinigameModuleKind.LaneDodge);

        [MenuItem("Multitask/Stage/Apply Lane Castle Theme")]
        public static void Apply()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var stage = root.GetComponent<LaneDodgeStageLayout>();
                if (stage == null)
                {
                    throw new InvalidDataException($"{PrefabPath} has no LaneDodgeStageLayout.");
                }

                stage.WarningSprite = Load("lane-warning.svg");
                stage.FloorSprite = Load("lane-floor.svg");
                stage.WallSprite = Load("lane-wall.svg");
                stage.DustSprite = Load("lane-dust.svg");
                stage.SparkSprite = Load("lane-spark.svg");
                stage.GustSprite = Load("lane-gust.svg");
                stage.Backdrop.color = Stone;
                stage.StageCamera.backgroundColor = Stone;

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
