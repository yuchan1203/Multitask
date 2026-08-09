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
    public static class M4ProjectSetup
    {
        public const string ScenePath = "Assets/Multitask/Scenes/M4MovementWave.unity";
        public const string VariantFolder = "Assets/Multitask/Data/M4Variants";
        public const string AudioFolder = "Assets/Multitask/Audio/M4";
        public const string ReferenceFolder = "Assets/Multitask/SourceReference/M4";
        public const string WindowsBuildPath = "Builds/MultitaskM4/Multitask.exe";

        private static readonly ReferenceRow[] References =
        {
            new("c4451e53103bd8beed814dd2b4c73a1f.svg", "lane-board.svg"),
            new("86cec1b4c6fe664eeb05f21006b058e6.svg", "lane-hazard.svg"),
            new("b862a47a645618c3fe64c7b7936a3b81.svg", "grid-player.svg"),
            new("7bde6a23d3e5fbec7ead3dbff8e118c8.svg", "grid-hazard.svg"),
            new("0e830ec4e50be03d988bb52ef862d59b.svg", "flight-player.svg"),
            new("b02a52561e6a0ec60d0608cff31d16bc.svg", "flight-obstacle.svg"),
            new("b862a47a645618c3fe64c7b7936a3b81.svg", "jump-player.svg"),
            new("af82144c9a2d6ea5268793d9d9e1288d.svg", "jump-obstacle.svg")
        };

        [MenuItem("Multitask/M4/Create or Refresh Movement Wave")]
        public static void CreateOrRefreshMovementWave()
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

            Debug.Log($"[M4ProjectSetup] Prepared {ScenePath} with {difficulties.Length} difficulties and {variants.Length} movement/collision variants.");
        }

        public static void RunFromCommandLine()
        {
            CreateOrRefreshMovementWave();
        }

        [MenuItem("Multitask/M4/Build Windows Movement Wave")]
        public static void BuildWindowsMovementWave()
        {
            CreateOrRefreshMovementWave();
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
                throw new InvalidOperationException($"M4 build failed: {report.summary.result}, errors={report.summary.totalErrors}");
            }

            Debug.Log($"[M4ProjectSetup] Windows build succeeded: {absoluteOutput} ({report.summary.totalSize} bytes).");
        }

        public static void BuildWindowsFromCommandLine()
        {
            BuildWindowsMovementWave();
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
                new VariantRow("m4-lane-dodge", "칸피하기 · A D", "게임//칸피하기 1", "게임//칸피하기 2"),
                new VariantRow("m4-xy-dodge", "칸피하기XY · 방향키", "게임//칸피하기XY 1", "게임//칸피하기XY 2", "게임//칸피하기XY 3"),
                new VariantRow("m4-fly", "날기 · SPACE", "게임//날기 1", "게임//날기 2"),
                new VariantRow("m4-jump", "점프 · ENTER", "게임//점프 1", "게임//점프 2")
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

        private static void CreateScene(DifficultyDefinition[] difficulties, MinigameDefinition[] familyDefinitions,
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
            audio.ConfigureMovementWaveForAuthoring(
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/move.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/spawn.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/hit.wav"));

            M3GameController controller = GetOrAddComponent<M3GameController>(core);
            controller.ConfigureMovementWaveForAuthoring(
                difficulties,
                variants,
                LoadSprite("lane-board.svg"),
                LoadSprite("lane-hazard.svg"),
                LoadSprite("grid-player.svg"),
                LoadSprite("grid-hazard.svg"),
                LoadSprite("flight-player.svg"),
                LoadSprite("flight-obstacle.svg"),
                LoadSprite("jump-player.svg"),
                LoadSprite("jump-obstacle.svg"));

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Could not save {ScenePath}.");
            }
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{ReferenceFolder}/{fileName}");
        }

        private static void EnsureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene> { new(ScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(scene => !string.Equals(scene.path, ScenePath, StringComparison.Ordinal)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ImportScratchReferences()
        {
            string sourceDirectory = ResolveScratchSourceDirectory();
            if (sourceDirectory == null)
            {
                Debug.LogWarning("[M4ProjectSetup] Scratch source directory was not found. Existing imported references will be used.");
                return;
            }

            foreach (ReferenceRow reference in References)
            {
                CopyIfChanged(sourceDirectory, reference.SourceName, $"{ReferenceFolder}/{reference.DestinationName}");
            }
            CopyIfChanged(sourceDirectory, "3841c03e8ec13dd4ffc50bff4f483a6b.wav", $"{AudioFolder}/move.wav");
            CopyIfChanged(sourceDirectory, "52b2965197c7d6f0851c1e88ab4a0e69.wav", $"{AudioFolder}/spawn.wav");
            CopyIfChanged(sourceDirectory, "f93d9e4c693bb86d6ea63ff862f07e65.wav", $"{AudioFolder}/hit.wav");
        }

        private static void ConfigureSvgSprites()
        {
            foreach (ReferenceRow reference in References)
            {
                string path = $"{ReferenceFolder}/{reference.DestinationName}";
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
                    Debug.LogWarning($"[M4ProjectSetup] SVG importer type property was not found for {path} ({importer.GetType().FullName}).");
                    continue;
                }
                if (svgType.intValue != 0)
                {
                    svgType.intValue = 0;
                    serializedImporter.ApplyModifiedPropertiesWithoutUndo();
                    importer.SaveAndReimport();
                }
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

        private readonly struct ReferenceRow
        {
            public ReferenceRow(string sourceName, string destinationName)
            {
                SourceName = sourceName;
                DestinationName = destinationName;
            }
            public string SourceName { get; }
            public string DestinationName { get; }
        }
    }
}
