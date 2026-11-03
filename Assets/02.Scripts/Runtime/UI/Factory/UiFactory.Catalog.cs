using Multitask.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class UiFactory
    {
        /// <summary>Name of the catalog video layer.</summary>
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

        /// <summary>Anchor point for a reference-pixel position measured from the top-left corner.</summary>
        private static Vector2 ReferenceAnchor(float x, float y) => new(x / MenuTheme.ReferenceWidth, 1f - y / MenuTheme.ReferenceHeight);

        private static void BuildCatalogLegend(Transform screen)
        {
            string[] labels = { "1축 이동", "2축 이동", "동작 키" };
            for (int index = 0; index < labels.Length; index++)
            {
                CatalogControlGroup group = (CatalogControlGroup)index;
                float left = 1278f + index * 200f;
                CreateGroupShape($"Legend{group}", screen, group, ReferenceAnchor(left + 17f, 75f), 34f);
                MenuTheme.TopLeftRect(left + 44f, 50f, left + 196f, 100f, out Vector2 labelMin, out Vector2 labelMax);
                CreateText($"Legend{group}Label", screen, labels[index], 24, FontStyle.Bold, TextAnchor.MiddleLeft,
                    labelMin, labelMax, MenuTheme.Ink);
            }
        }

        private static void BuildCatalogList(UiView view, Transform screen)
        {
            ThemeList list = BuildThemeList(screen, "CatalogList", "CatalogRow", CatalogDefinition.RequiredPageCount,
                CatalogListLeft, CatalogContentTop, CatalogListRight, CatalogListBottom, MenuTheme.Block);
            view.CatalogRows = list.Rows;
            view.CatalogRowBorders = list.Borders;
            view.CatalogRowFills = list.Fills;
            view.CatalogRowTags = list.Tags;
            view.CatalogRowNames = list.Names;
            view.CatalogRowShapes = new GameObject[list.Rows.Length * 3];
            for (int row = 0; row < list.Rows.Length; row++)
            {
                list.Names[row].rectTransform.offsetMax = new Vector2(-58f, 0f);
                for (int group = 0; group < 3; group++)
                {
                    view.CatalogRowShapes[row * 3 + group] = CreateGroupShape("Shape" + (CatalogControlGroup)group,
                        list.Rows[row].transform, (CatalogControlGroup)group, new Vector2(1f, 0.5f), 30f, new Vector2(-32f, 0f));
                }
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
            view.CatalogHeader.color = MenuTheme.Green;
            view.CatalogHeader.raycastTarget = false;
            AddRoundedCorners(view.CatalogHeader, MenuTheme.BlockRadius - MenuTheme.Border);
            view.CatalogHeaderTitle = CreateText("Title", headerRect, "-", 34, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0f), new Vector2(0.6f, 1f), MenuTheme.Ink);
            view.CatalogHeaderTitle.rectTransform.offsetMin = new Vector2(52f, 0f);
            view.CatalogHeaderShapes = new GameObject[3];
            for (int group = 0; group < 3; group++)
            {
                view.CatalogHeaderShapes[group] = CreateGroupShape("Shape" + (CatalogControlGroup)group, headerRect,
                    (CatalogControlGroup)group, new Vector2(0f, 0.5f), 32f, new Vector2(36f, 0f));
            }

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

        /// <summary>
        /// Control-group mark (§6.3): a circle for one-axis move, a diamond for two-axis move, a square for the action key.
        /// Drawn as images, not glyphs, so it does not depend on the font. Ink on the paper, never a colour.
        /// </summary>
        private static GameObject CreateGroupShape(string name, Transform parent, CatalogControlGroup group, Vector2 anchor, float size)
        {
            return CreateGroupShape(name, parent, group, anchor, size, Vector2.zero);
        }

        private static GameObject CreateGroupShape(
            string name, Transform parent, CatalogControlGroup group, Vector2 anchor, float size, Vector2 offset)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = GetUiWhiteSprite();
            image.color = MenuTheme.Ink;
            image.raycastTarget = false;
            switch (group)
            {
                case CatalogControlGroup.TwoAxis:
                    rect.sizeDelta = new Vector2(size * 0.76f, size * 0.76f);
                    rect.localEulerAngles = new Vector3(0f, 0f, 45f);
                    AddRoundedCorners(image, 3f);
                    break;
                case CatalogControlGroup.Action:
                    rect.sizeDelta = new Vector2(size * 0.84f, size * 0.84f);
                    AddRoundedCorners(image, 4f);
                    break;
                default:
                    rect.sizeDelta = new Vector2(size, size);
                    AddRoundedCorners(image, size * 0.5f);
                    break;
            }

            return rect.gameObject;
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
    }
}
