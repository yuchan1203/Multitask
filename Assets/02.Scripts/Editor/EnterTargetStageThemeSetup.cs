using System.IO;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Dresses Assets/03.Prefabs/Minigames/Stage/EnterTargetStage.prefab as a theatre stage with a spotlight: dark
    /// backdrop, and the pictures the module draws the planks, curtains, footlights, sparkles and confetti with. The actor
    /// and spotlight pictures keep their files (and GUIDs), so the prefab already points at the new art.
    /// Saving over the same path keeps the prefab GUID, so the minigame view set link stays. Safe to run again.
    /// Run it again after ArcadeStagePrefabBuilder.RebuildAll, which rebuilds the prefab from the code default.
    /// Batch: -executeMethod Multitask.EditorTools.EnterTargetStageThemeSetup.Apply
    /// </summary>
    public static class EnterTargetStageThemeSetup
    {
        private const string Folder = "Assets/04.Sprites/EnterTarget";

        /// <summary>The dark wood the planks are made of; the floor picture lies over it.</summary>
        public static readonly Color Wood = new Color32(0x2B, 0x1B, 0x17, 0xFF);

        /// <summary>The countdown number sits on a bright spotlight, so it is dark.</summary>
        public static readonly Color Countdown = new Color32(0x3A, 0x28, 0x14, 0xFF);

        private static string PrefabPath => ArcadeStagePrefabBuilder.PrefabPath(MinigameModuleKind.EnterTarget);

        [MenuItem("Multitask/Stage/Apply Enter Spotlight Theme")]
        public static void Apply()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var stage = root.GetComponent<EnterTargetStageLayout>();
                if (stage == null)
                {
                    throw new InvalidDataException($"{PrefabPath} has no EnterTargetStageLayout.");
                }

                stage.FloorSprite = Load("enter-floor.svg");
                stage.CurtainSprite = Load("enter-curtain.svg");
                stage.FootlightSprite = Load("enter-lights.svg");
                stage.ConfettiSprite = Load("enter-confetti.svg");
                stage.SparkleSprite = Load("enter-sparkle.svg");
                stage.CountdownTextColor = Countdown;
                stage.Backdrop.color = Wood;
                stage.StageCamera.backgroundColor = Wood;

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
