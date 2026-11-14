using System.IO;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Dresses Assets/03.Prefabs/Minigames/Stage/GridDodgeStage.prefab as a swimming pool: water backdrop, a lighter zone
    /// behind the 5 x 5 board, the bitten-ring picture, and the pictures the module draws ripples, splashes, bubbles and
    /// the drifting light with. The board, player and fin pictures keep their files (and GUIDs), so the prefab already
    /// points at the new art. Saving over the same path keeps the prefab GUID, so the minigame view set link stays.
    /// Safe to run again. Run it again after ArcadeStagePrefabBuilder.RebuildAll, which rebuilds the prefab from the
    /// code default.
    /// Batch: -executeMethod Multitask.EditorTools.GridDodgeStageThemeSetup.Apply
    /// </summary>
    public static class GridDodgeStageThemeSetup
    {
        private const string Folder = "Assets/04.Sprites/GridDodge";

        /// <summary>The pool water around the 5 x 5 zone.</summary>
        public static readonly Color Water = new Color32(0x3A, 0xAE, 0xD0, 0xFF);

        private static string PrefabPath => ArcadeStagePrefabBuilder.PrefabPath(MinigameModuleKind.GridDodge);

        [MenuItem("Multitask/Stage/Apply Grid Pool Theme")]
        public static void Apply()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var stage = root.GetComponent<GridDodgeStageLayout>();
                if (stage == null)
                {
                    throw new InvalidDataException($"{PrefabPath} has no GridDodgeStageLayout.");
                }

                stage.PlayerHitSprite = Load("grid-player-hit.svg");
                stage.RippleSprite = Load("grid-ripple.svg");
                stage.SplashSprite = Load("grid-splash.svg");
                stage.BubbleSprite = Load("grid-bubble.svg");
                stage.CausticsSprite = Load("grid-caustics.svg");
                stage.Backdrop.color = Water;
                stage.StageCamera.backgroundColor = Water;
                // The square behind the board: a paler patch of water around the rope frame.
                stage.Border.Renderer.color = new Color(1f, 1f, 1f, 0.22f);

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
