using Multitask.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class UiFactory
    {
        // Difficulty layout in 1920x1080 reference pixels from the top-left corner (GAME_DESIGN_SPEC §11, §17.3).
        // Same list + detail frame as the settings screen; one row per difficulty.
        private const int DifficultyCount = 6;
        private const float DifficultyListRowPitch = 110f;
        private const float DifficultyFrameBottom = 860f;
        private const float DifficultyDetailLeft = 586f;
        private const float DifficultyDetailRight = 1838f;

        /// <summary>TitleScene: pick one of the six difficulties, read its numbers and records, then start (toy theme).</summary>
        private static void BuildDifficultyScreen(UiView view, Transform canvas, bool randomizedSession)
        {
            view.DifficultyScreen = CreatePanel("DifficultyScreen", canvas, Vector2.zero, Vector2.one, MenuTheme.Paper);
            BuildDifficultyContents(view, view.DifficultyScreen.transform, randomizedSession);
            view.DifficultyScreen.SetActive(false);
        }

        /// <summary>Fills an (empty) difficulty screen. Also used to rebuild the screen inside the Title prefab in place.</summary>
        internal static void BuildDifficultyContents(UiView view, Transform screen, bool randomizedSession)
        {
            BuildThemeTopBar(screen, "DIFFICULTY", MenuTheme.Red, out view.DifficultyBackButton);

            float listBottom = CatalogContentTop + 2f * MenuTheme.Border + 24f + DifficultyCount * DifficultyListRowPitch;
            ThemeList list = BuildThemeList(screen, "DifficultyList", "DifficultyRow", DifficultyCount,
                CatalogListLeft, CatalogContentTop, CatalogListRight, listBottom, MenuTheme.Block);
            view.DifficultyRows = list.Rows;
            view.DifficultyRowBorders = list.Borders;
            view.DifficultyRowFills = list.Fills;
            view.DifficultyRowTags = list.Tags;
            view.DifficultyRowNames = list.Names;

            MenuTheme.TopLeftRect(CatalogDetailLeft, CatalogContentTop, CatalogDetailRight, DifficultyFrameBottom, out Vector2 frameMin, out Vector2 frameMax);
            GameObject frame = CreatePanel("DifficultyFrame", screen, frameMin, frameMax, MenuTheme.Ink, MenuTheme.BlockRadius);
            frame.GetComponent<Image>().raycastTarget = false;
            float frameHeight = DifficultyFrameBottom - CatalogContentTop;
            float headerBottom = (MenuTheme.Border + CatalogHeaderHeight) / frameHeight;

            RectTransform bodyRect = CreateRect("Body", frame.transform, Vector2.zero, new Vector2(1f, 1f - headerBottom));
            bodyRect.offsetMin = new Vector2(MenuTheme.Border, MenuTheme.Border);
            bodyRect.offsetMax = new Vector2(-MenuTheme.Border, -MenuTheme.Border);
            Image body = bodyRect.gameObject.AddComponent<Image>();
            body.sprite = GetUiWhiteSprite();
            body.color = MenuTheme.Block;
            body.raycastTarget = false;
            AddRoundedCorners(body, MenuTheme.BlockRadius - MenuTheme.Border);

            RectTransform headerRect = CreateRect("Header", frame.transform, new Vector2(0f, 1f - headerBottom), Vector2.one);
            headerRect.offsetMin = new Vector2(MenuTheme.Border, 0f);
            headerRect.offsetMax = new Vector2(-MenuTheme.Border, -MenuTheme.Border);
            view.DifficultyHeader = headerRect.gameObject.AddComponent<Image>();
            view.DifficultyHeader.sprite = GetUiWhiteSprite();
            view.DifficultyHeader.color = MenuTheme.Red;
            view.DifficultyHeader.raycastTarget = false;
            AddRoundedCorners(view.DifficultyHeader, MenuTheme.BlockRadius - MenuTheme.Border);
            view.DifficultyHeaderTitle = CreateText("Title", headerRect, "-", 34, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0f), new Vector2(0.6f, 1f), MenuTheme.Ink);
            view.DifficultyHeaderInfo = CreateText("Info", headerRect, "1 / 6", 24, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.4f, 0f), new Vector2(0.98f, 1f), MenuTheme.Ink);

            MenuTheme.TopLeftRect(DifficultyDetailLeft, 268f, DifficultyDetailRight, DifficultyFrameBottom - 20f, out Vector2 detailMin, out Vector2 detailMax);
            view.DifficultyDetailText = CreateText("DifficultyDetail", screen, "-", 32, FontStyle.Normal, TextAnchor.MiddleLeft,
                detailMin, detailMax, MenuTheme.Ink);
            view.DifficultyDetailText.textWrappingMode = TextWrappingModes.Normal;
            view.DifficultyDetailText.alignment = TextAlignmentOptions.TopLeft;
            view.DifficultyDetailText.lineSpacing = 28f;

            MenuTheme.TopLeftRect(1518f, DifficultyFrameBottom + 20f, CatalogDetailRight, DifficultyFrameBottom + 110f, out Vector2 startMin, out Vector2 startMax);
            view.DifficultyStartButton = CreateThemeButton("DifficultyStart", screen, "시작 (Enter)", 30, startMin, startMax, MenuTheme.PrimaryAction);

            MenuTheme.TopLeftRect(CatalogListLeft, CatalogListBottom - 48f, 900f, CatalogListBottom, out Vector2 hintMin, out Vector2 hintMax);
            CreateText("DifficultyKeyHint", screen, "고르기  W S 또는 위 아래 방향키      시작  Enter      나가기  Esc", 22, FontStyle.Bold,
                TextAnchor.MiddleLeft, hintMin, hintMax, MenuTheme.MutedInk);
            MenuTheme.TopLeftRect(900f, CatalogListBottom - 48f, 1500f, CatalogListBottom, out Vector2 comboMin, out Vector2 comboMax);
            view.CombinationText = CreateText("CombinationPreview", screen,
                randomizedSession ? "이번 판 조합은 플레이 중 공개됩니다" : string.Empty, 22, FontStyle.Bold, TextAnchor.MiddleRight,
                comboMin, comboMax, MenuTheme.MutedInk);

            foreach (Button button in screen.GetComponentsInChildren<Button>(true))
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
        }
    }
}
