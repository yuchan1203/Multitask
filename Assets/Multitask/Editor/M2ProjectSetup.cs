using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Bootstrap;
using Multitask.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Multitask.Editor
{
    public static class M2ProjectSetup
    {
        public const string CoreScenePath = "Assets/Multitask/Scenes/M2Core.unity";
        public const string DifficultyFolder = "Assets/Multitask/Data/Difficulties";
        public const string MinigameFolder = "Assets/Multitask/Data/Minigames";

        [MenuItem("Multitask/M2/Create or Refresh Core Assets")]
        public static void CreateOrRefreshCoreAssets()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(DifficultyFolder);
            EnsureFolder(MinigameFolder);
            EnsureFolder("Assets/Multitask/Scenes");

            DifficultyDefinition[] difficulties = CreateDifficultyDefinitions();
            MinigameDefinition[] minigames = CreateMinigameDefinitions();
            CreateCoreScene(difficulties, minigames);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[M2ProjectSetup] Created {difficulties.Length} difficulties, {minigames.Length} minigames, and {CoreScenePath}.");
        }

        public static void RunFromCommandLine()
        {
            CreateOrRefreshCoreAssets();
        }

        private static DifficultyDefinition[] CreateDifficultyDefinitions()
        {
            var rows = new[]
            {
                new DifficultyRow(1, "매우 쉬움", 100f, 10f, false, ""),
                new DifficultyRow(2, "쉬움", 80f, 30f, false, ""),
                new DifficultyRow(3, "보통", 60f, 60f, false, ""),
                new DifficultyRow(4, "어려움", 40f, 90f, false, ""),
                new DifficultyRow(5, "매우 어려움", 20f, 120f, false, ""),
                new DifficultyRow(6, "최종", 1f, 150f, true, "1203")
            };

            return rows.Select(row =>
            {
                string assetPath = $"{DifficultyFolder}/{row.Id:00}_{SanitizeFileName(row.Label)}.asset";
                DifficultyDefinition asset = LoadOrCreate<DifficultyDefinition>(assetPath);
                asset.Configure(row.Id, row.Label, row.Health, row.Seconds, row.Hidden, row.Code);
                EditorUtility.SetDirty(asset);
                return asset;
            }).ToArray();
        }

        private static MinigameDefinition[] CreateMinigameDefinitions()
        {
            var rows = new[]
            {
                new MinigameRow("dodge", "피하기", "게임//피하기 1", "게임//피하기 2"),
                new MinigameRow("shoot", "쏘기", "게임//쏘기 1", "게임//쏘기 2", "게임//쏘기 3"),
                new MinigameRow("catch", "받기", "게임//받기 1", "게임//받기 2"),
                new MinigameRow("lane-dodge", "칸피하기", "게임//칸피하기 1", "게임//칸피하기 2"),
                new MinigameRow("balance", "균형", "게임//균형 1", "게임//균형 2"),
                new MinigameRow("jump", "점프", "게임//점프 1", "게임//점프 2"),
                new MinigameRow("archery", "양궁", "게임//양궁 1", "게임//양궁 2", "게임//양궁 3"),
                new MinigameRow("fly", "날기", "게임//날기 1", "게임//날기 2"),
                new MinigameRow("enter", "들어가기", "게임//들어가기 1", "게임//들어가기 2"),
                new MinigameRow("xy-dodge", "칸피하기XY", "게임//칸피하기XY 1", "게임//칸피하기XY 2", "게임//칸피하기XY 3"),
                new MinigameRow("click", "클릭", "게임//클릭 1", "게임//클릭 2")
            };

            return rows.Select(row =>
            {
                string assetPath = $"{MinigameFolder}/{row.Id}.asset";
                MinigameDefinition asset = LoadOrCreate<MinigameDefinition>(assetPath);
                asset.Configure(row.Id, row.Label, row.Targets);
                EditorUtility.SetDirty(asset);
                return asset;
            }).ToArray();
        }

        private static void CreateCoreScene(DifficultyDefinition[] difficulties, MinigameDefinition[] minigames)
        {
            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(CoreScenePath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);

            GameObject cameraObject = FindOrCreateRoot(scene, "Main Camera");
            Camera camera = GetOrAddComponent<Camera>(cameraObject);
            cameraObject.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            GameObject coreObject = FindOrCreateRoot(scene, "MultitaskCore");
            MultitaskBootstrap bootstrap = GetOrAddComponent<MultitaskBootstrap>(coreObject);
            InputActionAsset inputActions = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            bootstrap.ConfigureForAuthoring(inputActions, difficulties, minigames);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, CoreScenePath))
            {
                throw new InvalidOperationException($"Could not save {CoreScenePath}.");
            }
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

        private static string SanitizeFileName(string value)
        {
            var invalid = new HashSet<char>(System.IO.Path.GetInvalidFileNameChars());
            return new string(value.Where(character => !invalid.Contains(character)).ToArray());
        }

        private readonly struct DifficultyRow
        {
            public DifficultyRow(int id, string label, float health, float seconds, bool hidden, string code)
            {
                Id = id;
                Label = label;
                Health = health;
                Seconds = seconds;
                Hidden = hidden;
                Code = code;
            }

            public int Id { get; }
            public string Label { get; }
            public float Health { get; }
            public float Seconds { get; }
            public bool Hidden { get; }
            public string Code { get; }
        }

        private readonly struct MinigameRow
        {
            public MinigameRow(string id, string label, params string[] targets)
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
