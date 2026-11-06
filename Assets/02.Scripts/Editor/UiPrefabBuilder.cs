using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Multitask.EditorTools
{
    /// <summary>
    /// Generates the editable assets that the code used to build at runtime:
    /// UI prefabs per content scene, minigame view prefabs, and the five scenes (Boot + Title/Guide/Setting/Game).
    /// After generation the prefabs are the source of truth; regenerating overwrites manual prefab edits.
    /// </summary>
    public static class UiPrefabBuilder
    {
        public const string UiPrefabFolder = "Assets/03.Prefabs/UI";
        public const string MinigamePrefabFolder = "Assets/03.Prefabs/Minigames";
        public const string MinigameViewSetPath = "Assets/07.Datas/Visuals/MinigameViews.asset";

        private static readonly UiHalf[] Halves = { UiHalf.Title, UiHalf.Guide, UiHalf.Setting, UiHalf.Game };

        public static string UiPrefabPath(UiHalf half) => $"{UiPrefabFolder}/{UiLayout.CanvasName(half)}.prefab";

        public static string ScenePath(UiHalf half) => GameController.ScenePathFor(half);

        [MenuItem("Multitask/UI/Rebuild UI Prefabs From Code")]
        public static void RebuildUiFromMenu()
        {
            if (!Confirm("UI 프리팹 다시 만들기", "TitleUI·GuideUI·SettingUI·GameUI 프리팹을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다."))
            {
                return;
            }

            foreach (UiHalf half in Halves) BuildUiPrefab(half);
        }

        /// <summary>
        /// Adds the intro video layer and skip hint to TitleUI.prefab in place, keeping every manual prefab edit.
        /// Batch: -executeMethod Multitask.EditorTools.UiPrefabBuilder.AddIntroVideoToTitlePrefab
        /// </summary>
        [MenuItem("Multitask/UI/Add Intro Video To Title Prefab")]
        public static void AddIntroVideoToTitlePrefab()
        {
            string path = UiPrefabPath(UiHalf.Title);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiLayout layout = root.GetComponent<UiLayout>();
                if (layout == null || !UiLayout.EnsureIntroVideo(layout.View))
                {
                    Debug.Log($"[UiPrefabBuilder] {path} already has the intro video layer");
                    return;
                }

                EditorUtility.SetDirty(layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[UiPrefabBuilder] added the intro video layer to {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Removes the legacy logo screen (MULTI / TASK, subtitle, start button, stripes) from TitleUI.prefab in place,
        /// leaving the intro video, the main menu and every other prefab edit alone.
        /// Batch: -executeMethod Multitask.EditorTools.UiPrefabBuilder.RemoveLegacyIntroFromTitlePrefab
        /// </summary>
        [MenuItem("Multitask/UI/Remove Legacy Intro Logo From Title Prefab")]
        public static void RemoveLegacyIntroFromTitlePrefab()
        {
            string path = UiPrefabPath(UiHalf.Title);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiLayout layout = root.GetComponent<UiLayout>();
                if (layout == null || !UiLayout.RemoveLegacyIntroLogo(layout.View))
                {
                    Debug.Log($"[UiPrefabBuilder] {path} has no legacy intro logo");
                    return;
                }

                EditorUtility.SetDirty(layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[UiPrefabBuilder] removed the legacy intro logo from {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Replaces the main menu inside TitleUI.prefab with the quadrant menu (images from
        /// Assets/Resources/UI/MainMenu), leaving the intro, difficulty and every other prefab edit alone.
        /// Batch: -executeMethod Multitask.EditorTools.UiPrefabBuilder.RebuildTitleMainMenu
        /// </summary>
        [MenuItem("Multitask/UI/Rebuild Main Menu In Title Prefab")]
        public static void RebuildTitleMainMenu()
        {
            AssetDatabase.Refresh();
            string path = UiPrefabPath(UiHalf.Title);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiLayout layout = root.GetComponent<UiLayout>();
                if (layout == null || !UiLayout.RebuildMainMenu(layout.View))
                {
                    Debug.LogError($"[UiPrefabBuilder] {path} has no main menu screen");
                    return;
                }

                EditorUtility.SetDirty(layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[UiPrefabBuilder] rebuilt the quadrant main menu in {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Replaces the difficulty screen inside TitleUI.prefab with the current list + detail layout, leaving the intro,
        /// the main menu and every other prefab edit alone.
        /// Batch: -executeMethod Multitask.EditorTools.UiPrefabBuilder.RebuildTitleDifficulty
        /// </summary>
        [MenuItem("Multitask/UI/Rebuild Difficulty Screen In Title Prefab")]
        public static void RebuildTitleDifficulty()
        {
            string path = UiPrefabPath(UiHalf.Title);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiLayout layout = root.GetComponent<UiLayout>();
                if (layout == null || !UiLayout.RebuildDifficulty(layout.View))
                {
                    Debug.LogError($"[UiPrefabBuilder] {path} has no difficulty screen");
                    return;
                }

                StripNonAssetReferences(root);
                EditorUtility.SetDirty(layout);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[UiPrefabBuilder] rebuilt the difficulty screen in {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Rebuilds GuideUI.prefab (catalog and practice picker) from code and GuideScene with it, leaving the other
        /// UI prefabs alone. The catalog has no manual prefab edits; its layout lives in UiFactory.Catalog.
        /// Batch: -executeMethod Multitask.EditorTools.UiPrefabBuilder.RebuildGuideUi
        /// </summary>
        [MenuItem("Multitask/UI/Rebuild Guide UI (Catalog)")]
        public static void RebuildGuideUi()
        {
            BuildUiPrefab(UiHalf.Guide);
            BuildContentScene(UiHalf.Guide);
            EditorSceneManager.OpenScene(GameController.BootScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UiPrefabBuilder] rebuilt {UiPrefabPath(UiHalf.Guide)} and {ScenePath(UiHalf.Guide)}");
        }

        [MenuItem("Multitask/Minigames/Rebuild View Prefabs From Code")]
        public static void RebuildMinigamesFromMenu()
        {
            if (!Confirm("미니게임 프리팹 다시 만들기", "Assets/03.Prefabs/Minigames의 11개 프리팹을 코드 기본 배치로 덮어씁니다. 프리팹에서 직접 바꾼 내용은 사라집니다."))
            {
                return;
            }

            BuildMinigameViews(FindBootController());
        }

        /// <summary>
        /// Batch entry point (-executeMethod Multitask.EditorTools.UiPrefabBuilder.SetupAll): creates BootScene from the
        /// scene that holds the services if needed, then (re)builds every prefab, the content scenes and Build Settings.
        /// </summary>
        public static void SetupAll()
        {
            EnsureBootScene();
            foreach (UiHalf half in Halves) BuildUiPrefab(half);
            BuildMinigameViews(FindBootController());
            AssignViewSet();
            foreach (UiHalf half in Halves) BuildContentScene(half);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(GameController.BootScenePath, true),
                new EditorBuildSettingsScene(GameController.TitleScenePath, true),
                new EditorBuildSettingsScene(GameController.GuideScenePath, true),
                new EditorBuildSettingsScene(GameController.SettingScenePath, true),
                new EditorBuildSettingsScene(GameController.GameScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[UiPrefabBuilder] scenes, UI prefabs and minigame prefabs are ready");
        }

        public static GameObject BuildUiPrefab(UiHalf half)
        {
            Directory.CreateDirectory(UiPrefabFolder);
            var owner = new GameObject("UiPrefabBuildOwner");
            try
            {
                UiLayout layout = UiLayout.BuildForPrefab(owner.transform, half);
                if (half == UiHalf.Title)
                {
                    // The scene loads before GameController calls ShowOnly; only the intro may be visible in between.
                    foreach (Transform child in layout.GetComponentsInChildren<Transform>(true))
                    {
                        if (child.name == "MainMenuScreen" || child.name == "DifficultyScreen") child.gameObject.SetActive(false);
                    }
                }

                StripNonAssetReferences(layout.gameObject);
                return Save(layout.gameObject, UiPrefabPath(half));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        public static MinigameViewSet BuildMinigameViews(GameController controller)
        {
            Directory.CreateDirectory(MinigamePrefabFolder);
            MinigameModuleFactory factory = controller.CreateDefaultViewFactory();
            var owner = new GameObject("MinigameViewBuildOwner", typeof(RectTransform));
            var entries = new List<MinigameViewSet.Entry>();
            try
            {
                // Same size as a session play area: a whole slot (1920x1080 reference, no padding or title strip).
                ((RectTransform)owner.transform).sizeDelta = new Vector2(911f, 482f);
                foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
                {
                    // Flight and Catch are world stages (Stage/*.prefab), not UI views.
                    if (kind == MinigameModuleKind.Unknown || kind == MinigameModuleKind.Flight || kind == MinigameModuleKind.Catch || kind == MinigameModuleKind.Archery || kind == MinigameModuleKind.Balance) continue;
                    MinigameViewLayout view = factory.BuildDefaultView(kind, (RectTransform)owner.transform);
                    view.name = $"{kind}View";
                    StripNonAssetReferences(view.gameObject);
                    GameObject saved = Save(view.gameObject, $"{MinigamePrefabFolder}/{kind}View.prefab");
                    entries.Add(new MinigameViewSet.Entry { Kind = kind, Prefab = saved.GetComponent<MinigameViewLayout>() });
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }

            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            if (viewSet == null)
            {
                viewSet = ScriptableObject.CreateInstance<MinigameViewSet>();
                AssetDatabase.CreateAsset(viewSet, MinigameViewSetPath);
            }

            viewSet.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(viewSet);
            AssetDatabase.SaveAssets();
            return viewSet;
        }

        public static Sprite[] LoadFlightClouds()
        {
            return new[] { "a", "b", "c", "d" }
                .Select(letter => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/04.Sprites/Flight/Cloud-{letter}.png"))
                .Where(sprite => sprite != null)
                .ToArray();
        }

        /// <summary>BootScene holds the services. On first setup it is split off the scene that has the GameController.</summary>
        private static void EnsureBootScene()
        {
            if (File.Exists(GameController.BootScenePath))
            {
                return;
            }

            Scene source = EditorSceneManager.OpenScene(GameController.GameScenePath, OpenSceneMode.Single);
            Scene boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            foreach (GameObject root in source.GetRootGameObjects())
            {
                SceneManager.MoveGameObjectToScene(root, boot);
            }

            if (!EditorSceneManager.SaveScene(boot, GameController.BootScenePath))
            {
                throw new IOException($"Could not save {GameController.BootScenePath}.");
            }

            EditorSceneManager.SaveScene(source);
        }

        private static void BuildContentScene(UiHalf half)
        {
            string path = ScenePath(half);
            Scene scene = File.Exists(path)
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Content scenes carry only UI; camera, light and services come from BootScene.
            foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);

            var guard = new GameObject("ContentSceneGuard", typeof(ContentSceneGuard));
            SceneManager.MoveGameObjectToScene(guard, scene);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPath(half));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // Note: ImageWithRoundedCorners runs in edit mode and gives each image a material on enable, so the saved
            // scene carries m_Material overrides. They are harmless; the component rebuilds its material at runtime.
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException($"Could not save {path}.");
            }
        }

        private static void AssignViewSet()
        {
            Scene boot = EditorSceneManager.OpenScene(GameController.BootScenePath, OpenSceneMode.Single);
            // Load after opening the scene: a Single-mode open unloads assets nothing references yet.
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            GameController controller = FindController(boot);
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("minigameViews").objectReferenceValue = viewSet;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(boot);
            if (!EditorSceneManager.SaveScene(boot) || viewSet == null)
            {
                throw new IOException($"Could not link {MinigameViewSetPath} into {GameController.BootScenePath}.");
            }
        }

        private static GameController FindBootController()
        {
            Scene boot = EditorSceneManager.OpenScene(GameController.BootScenePath, OpenSceneMode.Single);
            return FindController(boot);
        }

        private static GameController FindController(Scene scene)
        {
            GameController controller = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<GameController>(true))
                .FirstOrDefault(value => value != null);
            return controller != null ? controller : throw new InvalidOperationException($"{scene.path} has no GameController.");
        }

        private static GameObject Save(GameObject root, string path)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success)
            {
                throw new IOException($"Could not save {path}.");
            }

            return saved;
        }

        private static bool Confirm(string title, string message)
        {
            return Application.isBatchMode || EditorUtility.DisplayDialog(title, message, "덮어쓰기", "취소");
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
