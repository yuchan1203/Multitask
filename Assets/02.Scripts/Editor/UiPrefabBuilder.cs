using System.IO;
using Multitask.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Creates Assets/03.Prefabs/UI/GameUI.prefab from the code-defined layout (UiFactory) and points the
    /// Main scene's GameController at it. After that the prefab is the source of truth for the UI layout;
    /// rebuilding overwrites manual prefab edits.
    /// </summary>
    public static class UiPrefabBuilder
    {
        public const string PrefabPath = "Assets/03.Prefabs/UI/GameUI.prefab";
        private const string MainScenePath = "Assets/01.Scenes/Main.unity";

        [MenuItem("Multitask/UI/Rebuild UI Prefab From Code")]
        public static void RebuildFromMenu()
        {
            if (File.Exists(PrefabPath) &&
                !EditorUtility.DisplayDialog("UI 프리팹 다시 만들기",
                    "GameUI.prefab을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다.", "덮어쓰기", "취소"))
            {
                return;
            }

            GameObject prefab = Build();
            AssignToMainScene(prefab);
            Selection.activeObject = prefab;
        }

        /// <summary>Batch-mode entry point: -executeMethod Multitask.EditorTools.UiPrefabBuilder.BuildAndAssign</summary>
        public static void BuildAndAssign()
        {
            GameObject prefab = Build();
            AssignToMainScene(prefab);
        }

        public static GameObject Build()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath)!);
            var owner = new GameObject("UiPrefabBuildOwner");
            try
            {
                UiLayout layout = UiLayout.BuildForPrefab(owner.transform);
                StripNonAssetReferences(layout.gameObject);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(layout.gameObject, PrefabPath, out bool success);
                if (!success)
                {
                    throw new IOException($"Could not save {PrefabPath}.");
                }

                Debug.Log($"[UiPrefabBuilder] saved {PrefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static void AssignToMainScene(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            GameController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<GameController>(true);
                if (controller != null) break;
            }

            if (controller == null)
            {
                throw new System.InvalidOperationException("Main scene has no GameController.");
            }

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("uiPrefab").objectReferenceValue = prefab.GetComponent<UiLayout>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UiPrefabBuilder] {MainScenePath} now uses {PrefabPath}");
        }

        // Anything generated in memory (white sprites, rounded-corner materials, repeat textures) cannot be saved
        // into a prefab; leave those slots empty so the runtime recreates them.
        private static void StripNonAssetReferences(GameObject root)
        {
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != null && !EditorUtility.IsPersistent(image.sprite)) image.sprite = null;
                if (image.material != null && image.material != image.defaultMaterial && !EditorUtility.IsPersistent(image.material)) image.material = null;
            }

            foreach (RawImage rawImage in root.GetComponentsInChildren<RawImage>(true))
            {
                if (rawImage.texture != null && !EditorUtility.IsPersistent(rawImage.texture)) rawImage.texture = null;
                if (rawImage.material != null && rawImage.material != rawImage.defaultMaterial && !EditorUtility.IsPersistent(rawImage.material)) rawImage.material = null;
            }
        }
    }
}
