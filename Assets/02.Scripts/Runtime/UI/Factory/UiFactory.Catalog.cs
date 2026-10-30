using Multitask.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class UiFactory
    {
        /// <summary>Name of the catalog video layer; the high-contrast pass leaves it alone (see GameUiPresenter).</summary>
        internal const string CatalogVideoName = "CatalogVideo";

        // Catalog layout in 1920x1080 reference pixels from the top-left corner (GAME_DESIGN_SPEC §6.3, §17.3).
        private const float CatalogContentTop = 150f;
        private const float CatalogListLeft = 42f;
        private const float CatalogListRight = 510f;
        private const float CatalogListBottom = 1044f;
        private const float CatalogDetailLeft = 546f;
        private const float CatalogDetailRight = 1878f;
        private const float CatalogHeaderHeight = 72f;

        /// <summary>
        /// Video aspect: the session slot's play area (838x376 at 1080p). The catalog videos are recorded at twice
        /// that size (<see cref="CatalogVideoPlayer.Width"/> x <see cref="CatalogVideoPlayer.Height"/>).
        /// </summary>
        internal const float CatalogVideoAspect = (float)CatalogVideoPlayer.Width / CatalogVideoPlayer.Height;

        /// <summary>GuideScene: the catalog (list + detail, toy theme) and the practice picker.</summary>
        private static void BuildGuideScreens(UiView view, RectTransform canvas, bool randomizedSession)
        {
            view.CatalogScreen = CreatePanel("CatalogScreen", canvas, Vector2.zero, Vector2.one, MenuTheme.Paper);
            Transform screen = view.CatalogScreen.transform;
            BuildThemeTopBar(screen, "GUIDE", MenuTheme.Green, out view.CatalogBackButton);
            BuildCatalogLegend(screen);
            BuildCatalogList(view, screen);
            BuildCatalogDetail(view, screen);
            view.CatalogPracticeButton.gameObject.SetActive(randomizedSession);
            BuildPracticeSetupPanel(view);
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

        private static void BuildCatalogLegend(Transform screen)
        {
            string[] labels = { "1축 이동", "2축 이동", "동작 키" };
            for (int index = 0; index < labels.Length; index++)
            {
                CatalogControlGroup group = (CatalogControlGroup)index;
                float left = 1278f + index * 200f;
                MenuTheme.TopLeftRect(left, 58f, left + 34f, 92f, out Vector2 swatchMin, out Vector2 swatchMax);
                CreateThemeBlock($"Legend{group}", screen, swatchMin, swatchMax, CatalogGroupColor(group), MenuTheme.TagRadius, pressable: false);
                MenuTheme.TopLeftRect(left + 44f, 50f, left + 196f, 100f, out Vector2 labelMin, out Vector2 labelMax);
                CreateText($"Legend{group}Label", screen, labels[index], 24, FontStyle.Bold, TextAnchor.MiddleLeft,
                    labelMin, labelMax, MenuTheme.Ink);
            }
        }

        private static void BuildCatalogList(UiView view, Transform screen)
        {
            MenuTheme.TopLeftRect(CatalogListLeft, CatalogContentTop, CatalogListRight, CatalogListBottom, out Vector2 listMin, out Vector2 listMax);
            Image list = CreateThemeBlock("CatalogList", screen, listMin, listMax, MenuTheme.Block, MenuTheme.BlockRadius, pressable: false);
            int count = CatalogDefinition.RequiredPageCount;
            view.CatalogRows = new Button[count];
            view.CatalogRowBorders = new Image[count];
            view.CatalogRowFills = new Image[count];
            view.CatalogRowTags = new Image[count];
            view.CatalogRowNames = new TMP_Text[count];
            const float padding = 12f;
            // Rows are laid out in the list fill's own space (0..1), top row first.
            float fillHeight = CatalogListBottom - CatalogContentTop - 2f * MenuTheme.Border;
            float fillWidth = CatalogListRight - CatalogListLeft - 2f * MenuTheme.Border;
            float pitch = (fillHeight - 2f * padding) / count;
            float side = padding / fillWidth;
            for (int index = 0; index < count; index++)
            {
                float top = (padding + index * pitch) / fillHeight;
                float bottom = (padding + (index + 1) * pitch - 6f) / fillHeight;
                GameObject row = CreatePanel($"CatalogRow{index + 1}", list.transform,
                    new Vector2(side, 1f - bottom), new Vector2(1f - side, 1f - top), Color.clear, 14f);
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
                tagFill.color = MenuTheme.Blue;
                tagFill.raycastTarget = false;
                AddRoundedCorners(tagFill, MenuTheme.TagRadius - 2f);
                CreateText("Number", tagRect, (index + 1).ToString("00"), 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, MenuTheme.Ink);

                TMP_Text name = CreateText("Name", row.transform, "-", 28, FontStyle.Bold, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, MenuTheme.Ink);
                name.rectTransform.offsetMin = new Vector2(92f, 0f);
                name.rectTransform.offsetMax = new Vector2(-12f, 0f);

                view.CatalogRows[index] = button;
                view.CatalogRowBorders[index] = border;
                view.CatalogRowFills[index] = fill;
                view.CatalogRowTags[index] = tagFill;
                view.CatalogRowNames[index] = name;
            }
        }

        private static void BuildCatalogDetail(UiView view, Transform screen)
        {
            // Header + video share one ink frame; the video keeps the session play-area aspect.
            float innerWidth = CatalogDetailRight - CatalogDetailLeft - 2f * MenuTheme.Border;
            float videoHeight = innerWidth / CatalogVideoAspect;
            float frameBottom = CatalogContentTop + MenuTheme.Border + CatalogHeaderHeight + MenuTheme.Border + videoHeight + MenuTheme.Border;
            MenuTheme.TopLeftRect(CatalogDetailLeft, CatalogContentTop, CatalogDetailRight, frameBottom, out Vector2 frameMin, out Vector2 frameMax);
            GameObject frame = CreatePanel("CatalogFrame", screen, frameMin, frameMax, MenuTheme.Ink, MenuTheme.BlockRadius);
            float frameHeight = frameBottom - CatalogContentTop;
            float headerBottom = (MenuTheme.Border + CatalogHeaderHeight) / frameHeight;

            RectTransform headerRect = CreateRect("Header", frame.transform, new Vector2(0f, 1f - headerBottom), Vector2.one);
            headerRect.offsetMin = new Vector2(MenuTheme.Border, 0f);
            headerRect.offsetMax = new Vector2(-MenuTheme.Border, -MenuTheme.Border);
            view.CatalogHeader = headerRect.gameObject.AddComponent<Image>();
            view.CatalogHeader.sprite = GetUiWhiteSprite();
            view.CatalogHeader.color = MenuTheme.Blue;
            view.CatalogHeader.raycastTarget = false;
            AddRoundedCorners(view.CatalogHeader, MenuTheme.BlockRadius - MenuTheme.Border);
            view.CatalogHeaderTitle = CreateText("Title", headerRect, "-", 34, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0f), new Vector2(0.6f, 1f), MenuTheme.Ink);
            view.CatalogHeaderInfo = CreateText("Info", headerRect, "01 / 11", 24, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.4f, 0f), new Vector2(0.98f, 1f), MenuTheme.Ink);

            RectTransform videoRect = CreateRect(CatalogVideoName, frame.transform, Vector2.zero, new Vector2(1f, 1f - headerBottom));
            videoRect.offsetMin = new Vector2(MenuTheme.Border, MenuTheme.Border);
            videoRect.offsetMax = new Vector2(-MenuTheme.Border, -MenuTheme.Border);
            view.CatalogVideoImage = videoRect.gameObject.AddComponent<RawImage>();
            view.CatalogVideoImage.color = MenuTheme.Paper;
            view.CatalogVideoImage.raycastTarget = false;
            view.CatalogVideoFallback = CreateText("Fallback", videoRect, "영상 준비 중", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, MenuTheme.Ink);
            view.CatalogVideoFallback.gameObject.SetActive(false);

            float cardTop = frameBottom + 22f;
            float cardBottom = cardTop + 118f;
            MenuTheme.TopLeftRect(CatalogDetailLeft, cardTop, 1494f, cardBottom, out Vector2 cardMin, out Vector2 cardMax);
            Image card = CreateThemeBlock("CatalogInfo", screen, cardMin, cardMax, MenuTheme.Block, MenuTheme.BlockRadius, pressable: false);
            view.CatalogDetailText = CreateText("CatalogDetail", card.transform, "-", 26, FontStyle.Normal, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, MenuTheme.Ink);
            view.CatalogDetailText.rectTransform.offsetMin = new Vector2(24f, 6f);
            view.CatalogDetailText.rectTransform.offsetMax = new Vector2(-18f, -6f);
            view.CatalogDetailText.textWrappingMode = TextWrappingModes.Normal;

            MenuTheme.TopLeftRect(1518f, cardTop + 14f, CatalogDetailRight, cardBottom - 4f, out Vector2 practiceMin, out Vector2 practiceMax);
            view.CatalogPracticeButton = CreateThemeButton("CatalogPractice", screen, "연습하기 (Enter)", 30, practiceMin, practiceMax, MenuTheme.PrimaryAction);

            MenuTheme.TopLeftRect(CatalogDetailLeft, CatalogListBottom - 48f, CatalogDetailRight, CatalogListBottom, out Vector2 hintMin, out Vector2 hintMax);
            CreateText("CatalogKeyHint", screen, "고르기  W S 또는 위 아래 방향키      연습  Enter      나가기  Esc", 22, FontStyle.Bold, TextAnchor.MiddleLeft,
                hintMin, hintMax, MenuTheme.MutedInk);
        }

        /// <summary>Colour of a catalog control group (§6.3): blue one-axis move, yellow two-axis move, red action key.</summary>
        internal static Color CatalogGroupColor(CatalogControlGroup group)
        {
            return group switch
            {
                CatalogControlGroup.TwoAxis => MenuTheme.Yellow,
                CatalogControlGroup.Action => MenuTheme.Red,
                _ => MenuTheme.Blue
            };
        }

        private static void BuildPracticeSetupPanel(UiView view)
        {
            view.PracticeSetupPanel = CreatePanel("PracticeSetupPanel", view.CatalogScreen.transform, Vector2.zero, Vector2.one, new Color(0.17f, 0.17f, 0.17f, 0.55f));
            Image card = CreateThemeBlock("PracticeSetupCard", view.PracticeSetupPanel.transform, new Vector2(0.28f, 0.3f), new Vector2(0.72f, 0.72f),
                MenuTheme.Paper, MenuTheme.BlockRadius, pressable: false);
            Transform cardRoot = card.transform;
            view.PracticeSetupTitle = CreateText("PracticeSetupTitle", cardRoot, "연습 | 조작 선택", 36, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.93f), MenuTheme.Ink);
            CreateText("PracticeSetupHint", cardRoot, "HP 100 · 피격당 1 · ESC로 언제든 종료", 22, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.6f), new Vector2(0.94f, 0.73f), MenuTheme.MutedInk);
            view.PracticeOptionButtons = new Button[PracticeOptions.Count];
            for (int index = 0; index < view.PracticeOptionButtons.Length; index++)
            {
                float left = 0.05f + index * 0.31f;
                view.PracticeOptionButtons[index] = CreateThemeButton($"PracticeOption{index + 1}", cardRoot, "-", 24,
                    new Vector2(left, 0.3f), new Vector2(left + 0.28f, 0.54f), MenuTheme.Block);
            }
            view.PracticeSetupBackButton = CreateThemeButton("PracticeSetupBack", cardRoot, "취소 (Esc)", 22,
                new Vector2(0.36f, 0.06f), new Vector2(0.64f, 0.22f), MenuTheme.Block);
            view.PracticeSetupPanel.SetActive(false);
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
