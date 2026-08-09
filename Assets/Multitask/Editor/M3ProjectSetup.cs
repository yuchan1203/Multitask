using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Data;
using Multitask.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Multitask.Editor
{
    public static class M3ProjectSetup
    {
        public const string ScenePath = "Assets/Multitask/Scenes/M3VerticalSlice.unity";
        public const string VariantFolder = "Assets/Multitask/Data/M3Variants";
        public const string AudioFolder = "Assets/Multitask/Audio/M3";
        public const string ReferenceFolder = "Assets/Multitask/SourceReference/M3";
        public const string WindowsBuildPath = "Builds/MultitaskM3/Multitask.exe";

        [MenuItem("Multitask/M3/Create or Refresh Vertical Slice")]
        public static void CreateOrRefreshVerticalSlice()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            M2ProjectSetup.CreateOrRefreshCoreAssets();
            EnsureFolder(VariantFolder);
            EnsureFolder(AudioFolder);
            EnsureFolder(ReferenceFolder);
            ImportScratchReferences();
            AssetDatabase.Refresh();
            ConfigureSvgSprites();

            DifficultyDefinition[] difficulties = LoadDifficulties();
            MinigameDefinition[] familyDefinitions = LoadFamilyDefinitions();
            MinigameDefinition[] variants = CreateVariantDefinitions();
            CreateScene(difficulties, familyDefinitions, variants);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[M3ProjectSetup] Prepared {ScenePath} with {difficulties.Length} difficulties and {variants.Length} playable variants.");
        }

        public static void RunFromCommandLine()
        {
            CreateOrRefreshVerticalSlice();
        }

        [MenuItem("Multitask/M3/Build Windows Vertical Slice")]
        public static void BuildWindowsVerticalSlice()
        {
            CreateOrRefreshVerticalSlice();
            string absoluteOutput = Path.GetFullPath(WindowsBuildPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutput) ?? throw new InvalidOperationException("Build directory is missing."));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = absoluteOutput,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"M3 build failed: {report.summary.result}, errors={report.summary.totalErrors}");
            }

            Debug.Log($"[M3ProjectSetup] Windows build succeeded: {absoluteOutput} ({report.summary.totalSize} bytes).");
        }

        public static void BuildWindowsFromCommandLine()
        {
            BuildWindowsVerticalSlice();
        }

        private static DifficultyDefinition[] LoadDifficulties()
        {
            return AssetDatabase.FindAssets("t:DifficultyDefinition", new[] { M2ProjectSetup.DifficultyFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<DifficultyDefinition>)
                .Where(definition => definition != null)
                .OrderBy(definition => definition.SourceId)
                .ToArray();
        }

        private static MinigameDefinition[] LoadFamilyDefinitions()
        {
            return AssetDatabase.FindAssets("t:MinigameDefinition", new[] { M2ProjectSetup.MinigameFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MinigameDefinition>)
                .Where(definition => definition != null)
                .OrderBy(definition => definition.Id, StringComparer.Ordinal)
                .ToArray();
        }

        private static MinigameDefinition[] CreateVariantDefinitions()
        {
            var rows = new[]
            {
                new VariantRow("m3-dodge-horizontal", "피하기 · ← →", "게임//피하기 1", "게임//피하기 2"),
                new VariantRow("m3-click-space", "클릭 · SPACE", "게임//클릭 1", "게임//클릭 2"),
                new VariantRow("m3-dodge-vertical", "피하기 · W S", "게임//피하기 1", "게임//피하기 2"),
                new VariantRow("m3-click-enter", "클릭 · ENTER", "게임//클릭 1", "게임//클릭 2")
            };

            return rows.Select(row =>
            {
                string path = $"{VariantFolder}/{row.Id}.asset";
                MinigameDefinition definition = LoadOrCreate<MinigameDefinition>(path);
                definition.Configure(row.Id, row.Label, row.Targets);
                EditorUtility.SetDirty(definition);
                return definition;
            }).ToArray();
        }

        private static void CreateScene(
            DifficultyDefinition[] difficulties,
            MinigameDefinition[] familyDefinitions,
            MinigameDefinition[] variants)
        {
            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject cameraObject = FindOrCreateRoot(scene, "Main Camera");
            Camera camera = GetOrAddComponent<Camera>(cameraObject);
            cameraObject.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.06f, 0.12f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            GameObject core = FindOrCreateRoot(scene, "MultitaskCore");
            MultitaskBootstrap bootstrap = GetOrAddComponent<MultitaskBootstrap>(core);
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            bootstrap.ConfigureForAuthoring(actions, difficulties, familyDefinitions);

            GameAudioService audio = GetOrAddComponent<GameAudioService>(core);
            audio.ConfigureForAuthoring(
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/dodge-projectile.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/dodge-heavy.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/dodge-hit.wav"));

            M3GameController controller = GetOrAddComponent<M3GameController>(core);
            controller.ConfigureForAuthoring(
                difficulties,
                variants,
                AssetDatabase.LoadAssetAtPath<Sprite>($"{ReferenceFolder}/dodge-player.svg"),
                AssetDatabase.LoadAssetAtPath<Sprite>($"{ReferenceFolder}/dodge-projectile.svg"),
                AssetDatabase.LoadAssetAtPath<Sprite>($"{ReferenceFolder}/dodge-heavy.svg"),
                AssetDatabase.LoadAssetAtPath<Sprite>($"{ReferenceFolder}/click-button.svg"));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Could not save {ScenePath}.");
            }
        }

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new(ScenePath, true)
            };
            scenes.AddRange(EditorBuildSettings.scenes.Where(scene => !string.Equals(scene.path, ScenePath, StringComparison.Ordinal)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ImportScratchReferences()
        {
            string sourceDirectory = ResolveScratchSourceDirectory();
            if (sourceDirectory == null)
            {
                Debug.LogWarning("[M3ProjectSetup] Scratch source directory was not found. Existing imported references will be used.");
                return;
            }

            CopyIfChanged(sourceDirectory, "906290c554e1bc8b587b1753bf297e7e.wav", $"{AudioFolder}/dodge-projectile.wav");
            CopyIfChanged(sourceDirectory, "ddc0dd0fbb29df0e966f1328fb4745ea.wav", $"{AudioFolder}/dodge-heavy.wav");
            CopyIfChanged(sourceDirectory, "8bf2e00a6a511b1af319cf4854d6df9d.wav", $"{AudioFolder}/dodge-hit.wav");
            CopyIfChanged(sourceDirectory, "b862a47a645618c3fe64c7b7936a3b81.svg", $"{ReferenceFolder}/dodge-player.svg");
            CopyIfChanged(sourceDirectory, "3ba7fa6802a822141fc3c036ae5d50ea.svg", $"{ReferenceFolder}/dodge-projectile.svg");
            CopyIfChanged(sourceDirectory, "b8615641e26f01ea81cb06fbbbb3e946.svg", $"{ReferenceFolder}/dodge-heavy.svg");
            CopyIfChanged(sourceDirectory, "9e0ca921b61949e7590820678ba21636.svg", $"{ReferenceFolder}/click-button.svg");
        }

        private static void ConfigureSvgSprites()
        {
            string[] paths =
            {
                $"{ReferenceFolder}/dodge-player.svg",
                $"{ReferenceFolder}/dodge-projectile.svg",
                $"{ReferenceFolder}/dodge-heavy.svg",
                $"{ReferenceFolder}/click-button.svg"
            };
            foreach (string path in paths)
            {
                AssetImporter importer = AssetImporter.GetAtPath(path);
                if (importer == null)
                {
                    continue;
                }

                var serializedImporter = new SerializedObject(importer);
                serializedImporter.Update();
                SerializedProperty svgType = serializedImporter.FindProperty("m_SvgType");
                if (svgType == null)
                {
                    Debug.LogWarning($"[M3ProjectSetup] SVG importer type property was not found for {path} ({importer.GetType().FullName}).");
                    continue;
                }

                if (svgType.intValue == 0)
                {
                    continue;
                }

                svgType.intValue = 0;
                serializedImporter.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
            }
        }

        private static string ResolveScratchSourceDirectory()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string candidate = Path.Combine(desktop, "임시 multitask 자료", "Multitask Classic - json");
            return Directory.Exists(candidate) ? candidate : null;
        }

        private static void CopyIfChanged(string sourceDirectory, string sourceName, string destinationAssetPath)
        {
            string sourcePath = Path.Combine(sourceDirectory, sourceName);
            string destinationPath = Path.GetFullPath(destinationAssetPath);
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException($"Scratch source asset is missing: {sourceName}", sourcePath);
            }

            if (File.Exists(destinationPath) && File.ReadAllBytes(sourcePath).SequenceEqual(File.ReadAllBytes(destinationPath)))
            {
                return;
            }

            File.Copy(sourcePath, destinationPath, true);
        }

        private static GameObject FindOrCreateRoot(Scene scene, string objectName)
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(gameObject => gameObject.name == objectName);
            if (root != null)
            {
                return root;
            }

            root = new GameObject(objectName);
            SceneManager.MoveGameObjectToScene(root, scene);
            return root;
        }

        private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string next = $"{current}/{parts[index]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }
                current = next;
            }
        }

        private readonly struct VariantRow
        {
            public VariantRow(string id, string label, params string[] targets)
            {
                Id = id;
                Label = label;
                Targets = targets;
            }

            public string Id { get; }
            public string Label { get; }
            public string[] Targets { get; }
        }
    }
}
