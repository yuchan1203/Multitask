using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class UiPrefabEditModeTests
    {
        private const string PrefabPath = "Assets/03.Prefabs/UI/GameUI.prefab";
        private const string MainScenePath = "Assets/01.Scenes/Main.unity";

        // Optional: only used when the game runs with randomizedSession off.
        private static readonly HashSet<string> OptionalFields = new() { nameof(UiView.NewCombinationButton) };

        [Test]
        public void BuildForPrefab_FillsEveryViewReference()
        {
            var owner = new GameObject("UiPrefabTestOwner");
            try
            {
                UiLayout layout = UiLayout.BuildForPrefab(owner.transform);
                Assert.That(MissingReferences(layout.View), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void GameUiPrefab_IsCompleteAndUsedByMainScene()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, $"{PrefabPath} is missing. Run Multitask > UI > Rebuild UI Prefab From Code.");
            UiLayout layout = prefab.GetComponent<UiLayout>();
            Assert.That(layout, Is.Not.Null);
            Assert.That(MissingReferences(layout.View), Is.Empty);
            TMPro.TMP_Text[] texts = prefab.GetComponentsInChildren<TMPro.TMP_Text>(true);
            Assert.That(texts, Is.Not.Empty);
            Assert.That(texts.Where(text => text.font != RuntimeFontProvider.Font).Select(text => text.name), Is.Empty,
                "Every prefab text must use the bundled Korean font.");
            Assert.That(prefab.GetComponentsInChildren<Nobi.UiRoundedCorners.ImageWithRoundedCorners>(true), Is.Not.Empty);

            var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            try
            {
                GameController controller = scene.GetRootGameObjects()
                    .Select(root => root.GetComponentInChildren<GameController>(true))
                    .First(value => value != null);
                var serialized = new SerializedObject(controller);
                Assert.That(serialized.FindProperty("uiPrefab").objectReferenceValue, Is.EqualTo(layout));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, removeScene: true);
            }
        }

        [Test]
        public void PlatformLayout_WebRemovesScreenRowWithoutLeavingAGap()
        {
            var owner = new GameObject("UiPlatformLayoutOwner");
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform).View;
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

        private static List<string> MissingReferences(UiView view)
        {
            var missing = new List<string>();
            foreach (FieldInfo field in typeof(UiView).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsNotSerialized || OptionalFields.Contains(field.Name))
                {
                    continue;
                }

                object value = field.GetValue(view);
                if (value is Object unityObject)
                {
                    if (unityObject == null) missing.Add(field.Name);
                }
                else if (value is System.Array array)
                {
                    if (array.Length == 0) missing.Add(field.Name);
                    for (int index = 0; index < array.Length; index++)
                    {
                        if (array.GetValue(index) is Object element && element == null) missing.Add($"{field.Name}[{index}]");
                    }
                }
                else if (value == null && typeof(Object).IsAssignableFrom(field.FieldType))
                {
                    missing.Add(field.Name);
                }
            }

            return missing;
        }
    }
}
