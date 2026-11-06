using System.Collections.Generic;
using Multitask.Data;
using Multitask.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Builds the world stage prefabs of the seven simple families (Assets/03.Prefabs/Minigames/Stage/{Kind}Stage.prefab)
    /// from the code-default stages, and links them into the minigame view set. After generation the prefabs are the
    /// source of truth; regenerating overwrites manual edits.
    /// </summary>
    public static class ArcadeStagePrefabBuilder
    {
        public static readonly MinigameModuleKind[] Kinds =
        {
            MinigameModuleKind.Dodge, MinigameModuleKind.ClickGauge, MinigameModuleKind.LaneDodge, MinigameModuleKind.GridDodge,
            MinigameModuleKind.Jump, MinigameModuleKind.Shoot, MinigameModuleKind.EnterTarget
        };

        public static string PrefabPath(MinigameModuleKind kind) => $"{FlightStagePrefabBuilder.StageFolder}/{kind}Stage.prefab";

        /// <summary>Builds every prefab of the seven families and links them into the view set.</summary>
        public static MinigameViewSet RebuildAll(MinigameModuleFactory factory)
        {
            FlightStagePrefabBuilder.EnsureFolder("Assets/03.Prefabs/Minigames", "Stage");
            FlightStagePrefabBuilder.EnsureFolder("Assets/04.Sprites/Flight", "Fx");
            Sprite whitePixel = FlightStagePrefabBuilder.EnsureSolidSprite($"{FlightStagePrefabBuilder.FxFolder}/white.png");
            Material spriteMaterial = FlightStagePrefabBuilder.EnsureMaterial($"{FlightStagePrefabBuilder.StageFolder}/StageSprite.mat", null);

            var entries = new List<MinigameViewSet.StageEntry>();
            foreach (MinigameModuleKind kind in Kinds)
            {
                MinigameStageLayout stage = factory.BuildDefaultStage(kind, null);
                try
                {
                    stage.SpriteMaterial = spriteMaterial;
                    foreach (SpriteRenderer renderer in stage.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        renderer.sharedMaterial = spriteMaterial;
                        // The runtime-built white sprite is not an asset; the prefab keeps a real one.
                        if (renderer.sprite != null && !AssetDatabase.Contains(renderer.sprite))
                        {
                            renderer.sprite = whitePixel;
                        }
                    }

                    // A plain box now has another sprite behind it; fit it to its size again.
                    foreach (StageSprite sprite in stage.GetComponentsInChildren<StageSprite>(true))
                    {
                        sprite.Refit();
                    }

                    stage.StageCamera.backgroundColor = stage.Backdrop.color;
                    GameObject saved = PrefabUtility.SaveAsPrefabAsset(stage.gameObject, PrefabPath(kind), out bool success);
                    if (!success)
                    {
                        throw new System.IO.IOException($"Could not save {PrefabPath(kind)}.");
                    }

                    entries.Add(new MinigameViewSet.StageEntry { Kind = kind, Prefab = saved.GetComponent<MinigameStageLayout>() });
                }
                finally
                {
                    Object.DestroyImmediate(stage.gameObject);
                }
            }

            var viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(UiPrefabBuilder.MinigameViewSetPath);
            if (viewSet == null)
            {
                viewSet = ScriptableObject.CreateInstance<MinigameViewSet>();
                AssetDatabase.CreateAsset(viewSet, UiPrefabBuilder.MinigameViewSetPath);
            }

            viewSet.SetStages(entries.ToArray());
            EditorUtility.SetDirty(viewSet);
            AssetDatabase.SaveAssets();
            return viewSet;
        }
    }
}
