using System;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class UiFactory
    {
        /// <summary>
        /// Folder (under Resources) written by <c>Tools/IntroVideo/render_intro.py --export-menu</c>: the title and
        /// label images plus layout.json, cut from the same frame the intro video ends on.
        /// </summary>
        internal const string MainMenuResourceFolder = "UI/MainMenu";

        // Same order as the intro: top left, top right, bottom left, bottom right.
        private static readonly Vector2[] QuadrantMin = { new(0f, 0.5f), new(0.5f, 0.5f), new(0f, 0f), new(0.5f, 0f) };
        private const int TitleQuadrant = 1;

        [Serializable]
        internal sealed class MainMenuLayoutData
        {
            public string[] colors;
            public string lineColor;
            public float lineWidthOfHeight;
            public MainMenuPart title;
            public MainMenuPart[] labels;
        }

        [Serializable]
        internal sealed class MainMenuPart
        {
            public string file;
            public string id;
            public int quadrant;
            public float[] anchorMin;
            public float[] anchorMax;
        }

        /// <summary>Generated layout, or the B3 intro values when the export is missing.</summary>
        internal static MainMenuLayoutData LoadMainMenuLayout()
        {
            TextAsset json = Resources.Load<TextAsset>(MainMenuResourceFolder + "/layout");
            MainMenuLayoutData data = json != null ? JsonUtility.FromJson<MainMenuLayoutData>(json.text) : null;
            if (data?.colors is { Length: 4 })
            {
                return data;
            }

            Debug.LogWarning($"[UiFactory] Resources/{MainMenuResourceFolder}/layout.json is missing; using the built-in main menu layout.");
            return new MainMenuLayoutData
            {
                colors = new[] { "#FF8A8A", "#FFE07A", "#9BE58A", "#7FC8FF" },
                lineColor = "#1A4E78",
                lineWidthOfHeight = 6f / 720f,
                labels = Array.Empty<MainMenuPart>()
            };
        }

        /// <summary>
        /// Main menu as four colour cells that continue the intro's last frame. PLAY (top left), GUIDE (bottom left)
        /// and SETTING (bottom right) are whole-cell buttons; MULTITASK sits in the top right.
        /// </summary>
        internal static void BuildQuadrantMainMenu(UiView view, Transform screen, bool randomizedSession)
        {
            MainMenuLayoutData layout = LoadMainMenuLayout();
            var cells = new RectTransform[4];
            for (int quadrant = 0; quadrant < cells.Length; quadrant++)
            {
                cells[quadrant] = CreateRect($"Quadrant{quadrant}", screen, QuadrantMin[quadrant], QuadrantMin[quadrant] + new Vector2(0.5f, 0.5f));
                Image fill = cells[quadrant].gameObject.AddComponent<Image>();
                fill.color = ParseColor(layout.colors[quadrant]);
                fill.raycastTarget = quadrant != TitleQuadrant;
            }

            QuadrantMenuItem play = CreateQuadrantItem(cells[0], layout, "play", "PLAY", out view.StartButton);
            QuadrantMenuItem guide = CreateQuadrantItem(cells[2], layout, "guide", "GUIDE", out view.CatalogButton);
            QuadrantMenuItem setting = CreateQuadrantItem(cells[3], layout, "setting", "SETTING", out view.SettingsButton);
            view.SettingsButton.interactable = randomizedSession;
            if (!randomizedSession) setting.Label.gameObject.SetActive(false);

            float lineHeight = layout.lineWidthOfHeight * 1080f;
            Color lineColor = ParseColor(layout.lineColor);
            CreateLine("LineHorizontal", screen, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, lineHeight), lineColor);
            CreateLine("LineVertical", screen, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(lineHeight, 0f), lineColor);

            Sprite titleSprite = LoadMainMenuSprite(layout.title?.file);
            if (titleSprite != null)
            {
                Image title = CreatePartImage("MenuTitle", screen, layout.title, Vector2.zero, Vector2.one, titleSprite);
                title.raycastTarget = false;
            }
            else
            {
                CreateText("MenuTitle", cells[TitleQuadrant], "MULTITASK", 120, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, MenuInk);
            }

            QuadrantMenu menu = screen.gameObject.AddComponent<QuadrantMenu>();
            menu.Bind(new[] { play, guide, setting });
            view.MainMenu = menu;
        }

        private static QuadrantMenuItem CreateQuadrantItem(RectTransform cell, MainMenuLayoutData layout, string id, string fallbackText, out Button button)
        {
            cell.name = "Menu" + fallbackText.Substring(0, 1) + fallbackText.Substring(1).ToLowerInvariant();
            Image fill = cell.GetComponent<Image>();
            button = cell.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;

            RectTransform highlightRect = CreateRect("Highlight", cell, Vector2.zero, Vector2.one);
            Image highlightImage = highlightRect.gameObject.AddComponent<Image>();
            highlightImage.color = Color.white;
            highlightImage.raycastTarget = false;
            CanvasGroup highlight = AddQuietCanvasGroup(highlightRect.gameObject);

            MainMenuPart part = Array.Find(layout.labels ?? Array.Empty<MainMenuPart>(), value => value.id == id);
            Sprite sprite = LoadMainMenuSprite(part?.file);
            Vector2 cellMin = cell.anchorMin;
            Vector2 cellMax = cell.anchorMax;
            GameObject labelObject;
            if (sprite != null)
            {
                Image image = CreatePartImage("Label", cell, part, cellMin, cellMax, sprite);
                image.raycastTarget = false;
                labelObject = image.gameObject;
            }
            else
            {
                labelObject = CreateText("Label", cell, fallbackText, 96, FontStyle.Bold, TextAnchor.MiddleCenter,
                    new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.7f), MenuInk).gameObject;
            }

            CanvasGroup label = AddQuietCanvasGroup(labelObject);
            QuadrantMenuItem item = cell.gameObject.AddComponent<QuadrantMenuItem>();
            item.Bind(label, highlight);
            return item;
        }

        /// <summary>Image placed by screen-normalised anchors from layout.json, re-expressed inside <paramref name="parent"/>.</summary>
        private static Image CreatePartImage(string name, Transform parent, MainMenuPart part, Vector2 parentMin, Vector2 parentMax, Sprite sprite)
        {
            Vector2 size = parentMax - parentMin;
            Vector2 min = (ToVector(part.anchorMin) - parentMin) / size;
            Vector2 max = (ToVector(part.anchorMax) - parentMin) / size;
            RectTransform rect = CreateRect(name, parent, min, max);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = Color.white;
            return image;
        }

        private static void CreateLine(string name, Transform parent, Vector2 min, Vector2 max, Vector2 thickness, Color color)
        {
            RectTransform rect = CreateRect(name, parent, min, max);
            rect.sizeDelta = thickness;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static CanvasGroup AddQuietCanvasGroup(GameObject target)
        {
            CanvasGroup group = target.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        private static Sprite LoadMainMenuSprite(string file)
        {
            return string.IsNullOrEmpty(file) ? null : Resources.Load<Sprite>($"{MainMenuResourceFolder}/{file}");
        }

        private static Vector2 ToVector(float[] values)
        {
            return values is { Length: 2 } ? new Vector2(values[0], values[1]) : Vector2.zero;
        }

        private static Color ParseColor(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.magenta;
        }
    }
}
