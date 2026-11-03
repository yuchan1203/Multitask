using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    /// <summary>Toy-theme building blocks (GAME_DESIGN_SPEC §17.3) shared by the catalog and the settings screen.</summary>
    internal static partial class UiFactory
    {
        /// <summary>Rows of a theme list: the button, ink border, fill, number tag and name of every row.</summary>
        private sealed class ThemeList
        {
            public Button[] Rows;
            public Image[] Borders;
            public Image[] Fills;
            public Image[] Tags;
            public TMP_Text[] Names;
        }

        /// <summary>Back button and the screen-name band (§17.3 top bar).</summary>
        private static void BuildThemeTopBar(Transform screen, string screenName, Color screenColor, out Button backButton)
        {
            MenuTheme.TopLeftRect(42f, 30f, 252f, 120f, out Vector2 backMin, out Vector2 backMax);
            backButton = CreateThemeButton("Back", screen, "메인 메뉴", 28, backMin, backMax, MenuTheme.Block);
            MenuTheme.TopLeftRect(276f, 30f, 636f, 120f, out Vector2 bandMin, out Vector2 bandMax);
            Image band = CreateThemeBlock("ScreenName", screen, bandMin, bandMax, screenColor, MenuTheme.BlockRadius, pressable: false);
            CreateText("Label", band.transform, screenName, 40, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, MenuTheme.Ink);
        }

        /// <summary>
        /// A white list block with <paramref name="count"/> numbered rows, top row first. Rows are named
        /// <c>{rowPrefix}{n}</c> and start out unselected (white fill, no border).
        /// </summary>
        private static ThemeList BuildThemeList(
            Transform screen, string listName, string rowPrefix, int count,
            float left, float top, float right, float bottom, Color tagColor)
        {
            MenuTheme.TopLeftRect(left, top, right, bottom, out Vector2 listMin, out Vector2 listMax);
            Image list = CreateThemeBlock(listName, screen, listMin, listMax, MenuTheme.Block, MenuTheme.BlockRadius, pressable: false);
            var result = new ThemeList
            {
                Rows = new Button[count],
                Borders = new Image[count],
                Fills = new Image[count],
                Tags = new Image[count],
                Names = new TMP_Text[count]
            };
            const float padding = 12f;
            // Rows are laid out in the list fill's own space (0..1), top row first.
            float fillHeight = bottom - top - 2f * MenuTheme.Border;
            float fillWidth = right - left - 2f * MenuTheme.Border;
            float pitch = (fillHeight - 2f * padding) / count;
            float side = padding / fillWidth;
            for (int index = 0; index < count; index++)
            {
                float rowTop = (padding + index * pitch) / fillHeight;
                float rowBottom = (padding + (index + 1) * pitch - 6f) / fillHeight;
                GameObject row = CreatePanel($"{rowPrefix}{index + 1}", list.transform,
                    new Vector2(side, 1f - rowBottom), new Vector2(1f - side, 1f - rowTop), Color.clear, 14f);
                Image border = row.GetComponent<Image>();
                RectTransform fillRect = CreateRect("Fill", row.transform, Vector2.zero, Vector2.one);
                fillRect.offsetMin = new Vector2(4f, 4f);
                fillRect.offsetMax = new Vector2(-4f, -4f);
                Image fill = fillRect.gameObject.AddComponent<Image>();
                fill.sprite = GetUiWhiteSprite();
                fill.color = MenuTheme.Block;
                fill.raycastTarget = true;
                AddRoundedCorners(fill, 10f);
                Button button = row.AddComponent<Button>();
                button.targetGraphic = fill;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ApplyThemeButtonTint(button);

                RectTransform tagRect = CreateRect("Tag", row.transform, new Vector2(0f, 0f), new Vector2(0f, 1f));
                tagRect.offsetMin = new Vector2(16f, 14f);
                tagRect.offsetMax = new Vector2(76f, -14f);
                Image tagBorder = tagRect.gameObject.AddComponent<Image>();
                tagBorder.color = MenuTheme.Ink;
                tagBorder.raycastTarget = false;
                AddRoundedCorners(tagBorder, MenuTheme.TagRadius);
                RectTransform tagFillRect = CreateRect("TagFill", tagRect, Vector2.zero, Vector2.one);
                tagFillRect.offsetMin = new Vector2(3f, 3f);
                tagFillRect.offsetMax = new Vector2(-3f, -3f);
                Image tagFill = tagFillRect.gameObject.AddComponent<Image>();
                tagFill.sprite = GetUiWhiteSprite();
                tagFill.color = tagColor;
                tagFill.raycastTarget = false;
                AddRoundedCorners(tagFill, MenuTheme.TagRadius - 2f);
                CreateText("Number", tagRect, (index + 1).ToString("00"), 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, MenuTheme.Ink);

                TMP_Text name = CreateText("Name", row.transform, "-", 28, FontStyle.Bold, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, MenuTheme.Ink);
                name.rectTransform.offsetMin = new Vector2(92f, 0f);
                name.rectTransform.offsetMax = new Vector2(-12f, 0f);

                result.Rows[index] = button;
                result.Borders[index] = border;
                result.Fills[index] = fill;
                result.Tags[index] = tagFill;
                result.Names[index] = name;
            }

            return result;
        }

        /// <summary>
        /// Ink-bordered block (§17.3). A pressable block has a thicker bottom border so it reads as a toy button.
        /// Returns the inner fill; its parent is the ink border.
        /// </summary>
        private static Image CreateThemeBlock(string name, Transform parent, Vector2 minimum, Vector2 maximum, Color fillColor, float radius, bool pressable)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, MenuTheme.Ink, radius);
            root.GetComponent<Image>().raycastTarget = false;
            RectTransform fillRect = CreateRect("Fill", root.transform, Vector2.zero, Vector2.one);
            fillRect.offsetMin = new Vector2(MenuTheme.Border, pressable ? MenuTheme.PressBorder : MenuTheme.Border);
            fillRect.offsetMax = new Vector2(-MenuTheme.Border, -MenuTheme.Border);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = GetUiWhiteSprite();
            fill.color = fillColor;
            fill.raycastTarget = pressable;
            AddRoundedCorners(fill, Mathf.Max(6f, radius - MenuTheme.Border));
            return fill;
        }

        private static Button CreateThemeButton(string name, Transform parent, string label, int fontSize, Vector2 minimum, Vector2 maximum, Color fillColor)
        {
            Image fill = CreateThemeBlock(name, parent, minimum, maximum, fillColor, MenuTheme.BlockRadius, pressable: true);
            GameObject root = fill.transform.parent.gameObject;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = fill;
            ApplyThemeButtonTint(button);
            CreateText("Label", fill.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), MenuTheme.Ink);
            return button;
        }

        /// <summary>White ink-bordered text field. The input field sits on the white fill, so a click anywhere in it focuses it.</summary>
        private static TMP_InputField CreateThemeInputField(
            string name, Transform parent, string placeholder, int fontSize,
            Vector2 minimum, Vector2 maximum, TMP_InputField.ContentType contentType, bool multiLine)
        {
            Image fill = CreateThemeBlock(name, parent, minimum, maximum, MenuTheme.Block, MenuTheme.BlockRadius, pressable: false);
            fill.raycastTarget = true;
            TMP_InputField input = fill.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = fill;
            Vector2 textMin = new(0.02f, 0.08f);
            Vector2 textMax = new(0.98f, 0.92f);
            const TextAnchor anchor = TextAnchor.MiddleLeft;
            TMP_Text text = CreateText("Text", fill.transform, string.Empty, fontSize, FontStyle.Bold, anchor, textMin, textMax, MenuTheme.Ink);
            text.textWrappingMode = multiLine ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            if (multiLine) text.alignment = TextAlignmentOptions.TopLeft;
            TMP_Text placeholderText = CreateText("Placeholder", fill.transform, placeholder, fontSize, FontStyle.Normal, anchor,
                textMin, textMax, MenuTheme.MutedInk);
            if (multiLine) placeholderText.alignment = TextAlignmentOptions.TopLeft;
            input.textViewport = text.rectTransform;
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.lineType = multiLine ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            input.contentType = contentType;
            return input;
        }

        private static void ApplyThemeButtonTint(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            button.colors = colors;
        }
    }
}
