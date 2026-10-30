using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Multitask.Tests.EditMode
{
    public sealed class UiPrefabEditModeTests
    {
        private const string UiPrefabFolder = "Assets/03.Prefabs/UI";
        private const string MinigamePrefabFolder = "Assets/03.Prefabs/Minigames";
        private const string MinigameViewSetPath = "Assets/07.Datas/Visuals/MinigameViews.asset";

        private static readonly UiHalf[] Halves = { UiHalf.Title, UiHalf.Guide, UiHalf.Setting, UiHalf.Game };

        [Test]
        public void ScenesSplitTheUiWithoutGapsOrOverlaps()
        {
            var owner = new GameObject("UiHalfTestOwner");
            try
            {
                var seen = new Dictionary<string, UiHalf>();
                foreach (UiHalf half in Halves)
                {
                    UiLayout layout = UiLayout.BuildForPrefab(owner.transform, half);
                    foreach (string field in SetReferences(layout.View).Where(name => name != nameof(UiView.Root)))
                    {
                        Assert.That(seen.ContainsKey(field), Is.False, $"{field} is built by more than one scene ({half})");
                        seen[field] = half;
                    }
                }

                IEnumerable<string> allFields = typeof(UiView).GetFields(BindingFlags.Public | BindingFlags.Instance)
                    .Where(field => !field.IsNotSerialized && field.Name != nameof(UiView.Root) && field.Name != nameof(UiView.NewCombinationButton))
                    .Select(field => field.Name);
                Assert.That(allFields.Where(name => !seen.ContainsKey(name)), Is.Empty, "Every UI reference belongs to one scene.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void UiPrefabs_MatchTheCodeLayoutAndUseTheBundledFont()
        {
            var owner = new GameObject("UiPrefabTestOwner");
            try
            {
                foreach (UiHalf half in Halves)
                {
                    string path = $"{UiPrefabFolder}/{UiLayout.CanvasName(half)}.prefab";
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Assert.That(prefab, Is.Not.Null, $"{path} is missing. Run Multitask > UI > Rebuild UI Prefabs From Code.");
                    UiLayout layout = prefab.GetComponent<UiLayout>();
                    Assert.That(layout, Is.Not.Null, path);
                    Assert.That(layout.Half, Is.EqualTo(half), path);

                    List<string> expected = SetReferences(UiLayout.BuildForPrefab(owner.transform, half).View).ToList();
                    Assert.That(expected.Except(SetReferences(layout.View)), Is.Empty, $"{path} lost references the game code needs.");

                    TMPro.TMP_Text[] texts = prefab.GetComponentsInChildren<TMPro.TMP_Text>(true);
                    Assert.That(texts, Is.Not.Empty, path);
                    Assert.That(texts.Where(text => text.font != RuntimeFontProvider.Font).Select(text => text.name), Is.Empty, path);
                    Assert.That(prefab.GetComponentsInChildren<Nobi.UiRoundedCorners.ImageWithRoundedCorners>(true), Is.Not.Empty, path);
                }
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void ContentScenesHoldTheirUiPrefabAndAGuard()
        {
            foreach (UiHalf half in Halves)
            {
                string scenePath = GameController.ScenePathFor(half);
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    GameObject[] roots = scene.GetRootGameObjects();
                    UiLayout layout = roots.Select(root => root.GetComponent<UiLayout>()).Single(value => value != null);
                    Assert.That(layout.Half, Is.EqualTo(half), scenePath);
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(layout.gameObject),
                        Is.EqualTo($"{UiPrefabFolder}/{UiLayout.CanvasName(half)}.prefab"), scenePath);
                    Assert.That(roots.Count(root => root.GetComponent<ContentSceneGuard>() != null), Is.EqualTo(1), scenePath);
                    Assert.That(roots.Any(root => root.GetComponentInChildren<Camera>(true) != null), Is.False,
                        $"{scenePath} must not add a second camera; BootScene owns it.");
                    Assert.That(roots.Any(root => root.GetComponentInChildren<GameController>(true) != null), Is.False, scenePath);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, removeScene: true);
                }
            }
        }

        [Test]
        public void BootSceneUsesTheMinigameViewSet()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            Assert.That(viewSet, Is.Not.Null);
            Scene scene = EditorSceneManager.OpenScene(GameController.BootScenePath, OpenSceneMode.Additive);
            try
            {
                GameController controller = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<GameController>(true))
                    .Single(value => value != null);
                Assert.That(new SerializedObject(controller).FindProperty("minigameViews").objectReferenceValue, Is.EqualTo(viewSet));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void MinigameViewPrefabs_CoverEveryFamilyWithTheRolesTheModuleNeeds()
        {
            MinigameViewSet viewSet = AssetDatabase.LoadAssetAtPath<MinigameViewSet>(MinigameViewSetPath);
            Assert.That(viewSet, Is.Not.Null);
            foreach (MinigameModuleKind kind in Enum.GetValues(typeof(MinigameModuleKind)))
            {
                if (kind == MinigameModuleKind.Unknown) continue;
                MinigameViewLayout view = viewSet.PrefabFor(kind);
                Assert.That(view, Is.Not.Null, $"{kind} has no view prefab");
                Assert.That(AssetDatabase.GetAssetPath(view), Is.EqualTo($"{MinigamePrefabFolder}/{kind}View.prefab"));
                Assert.That(view.Kind, Is.EqualTo(kind));
                Assert.That(RequiredRoles(kind).Where(role => RoleValue(view, role) == null), Is.Empty, $"{kind} view is missing roles");
            }
        }

        [Test]
        public void ApplyPlatformLayout_WebRemovesScreenRowWithoutLeavingAGap()
        {
            var owner = new GameObject("UiPlatformLayoutOwner");
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform, UiHalf.Setting).View;
                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: true);
                Assert.That(view.FullscreenToggleButton.gameObject.activeSelf, Is.True);

                var contrast = (RectTransform)view.ContrastToggleButton.transform;
                var display = (RectTransform)view.FullscreenToggleButton.transform;
                var actionA = (RectTransform)view.ActionRightShiftButton.transform;
                float delta = contrast.anchorMin.y - display.anchorMin.y;
                float actionBefore = actionA.anchorMin.y;
                float cardBefore = view.SettingsCard.anchorMin.y;
                float helpBefore = ((RectTransform)view.SettingsScreen.transform.Find("SettingsHelp")).anchorMin.y;

                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: false);
                UiLayout.ApplyPlatformLayout(view, screenControlsSupported: false);

                Assert.That(view.FullscreenToggleButton.gameObject.activeSelf, Is.False);
                Assert.That(view.ResolutionButton.gameObject.activeSelf, Is.False);
                Assert.That(actionA.anchorMin.y, Is.EqualTo(actionBefore + delta).Within(0.0001f), "Applied once, even when called twice.");
                Assert.That(view.SettingsCard.anchorMin.y, Is.EqualTo(cardBefore + delta).Within(0.0001f));
                Assert.That(((RectTransform)view.SettingsScreen.transform.Find("SettingsHelp")).anchorMin.y, Is.EqualTo(helpBefore));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static IEnumerable<string> RequiredRoles(MinigameModuleKind kind)
        {
            return kind switch
            {
                MinigameModuleKind.LaneDodge => new[] { "Player", "SpawnTemplate", "Background" },
                MinigameModuleKind.GridDodge => new[] { "Player", "SpawnTemplate", "Background", "Border" },
                MinigameModuleKind.Flight => new[] { "Player", "SpawnTemplate" },
                MinigameModuleKind.Jump => new[] { "Player", "SpawnTemplate", "Ground" },
                MinigameModuleKind.Dodge => new[] { "Player", "SpawnTemplate" },
                MinigameModuleKind.ClickGauge => new[] { "Button", "GaugeMask", "GaugeFill", "Label", "SpawnTemplate" },
                MinigameModuleKind.Shoot => new[] { "Player", "ShotTemplate", "SpawnTemplate" },
                MinigameModuleKind.Catch => new[] { "Player", "SpawnTemplate" },
                MinigameModuleKind.Archery => new[] { "Target", "Bow", "Arrow" },
                MinigameModuleKind.Balance => new[] { "Bar", "Ball" },
                MinigameModuleKind.EnterTarget => new[] { "Player", "Target", "Label" },
                _ => Array.Empty<string>()
            };
        }

        private static Object RoleValue(MinigameViewLayout view, string role)
        {
            var value = typeof(MinigameViewLayout).GetField(role).GetValue(view) as Object;
            return value != null ? value : null;
        }

        private static IEnumerable<string> SetReferences(UiView view)
        {
            foreach (FieldInfo field in typeof(UiView).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsNotSerialized) continue;
                object value = field.GetValue(view);
                bool isSet = value switch
                {
                    Object unityObject => unityObject != null,
                    Array array => array.Length > 0 && array.Cast<object>().All(item => item is not Object element || element != null),
                    _ => false
                };
                if (isSet) yield return field.Name;
            }
        }
    }
}
