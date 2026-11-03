using Multitask.Cloud;
using Multitask.Core;
using Multitask.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class UiFactory
    {
        /// <summary>Name of the row that holds the window/resolution controls; hidden as a whole on the web.</summary>
        internal const string SettingsDisplayRowName = "DisplayRow";

        // Settings layout in 1920x1080 reference pixels from the top-left corner (GAME_DESIGN_SPEC §14, §17.3).
        // Same list + detail frame as the catalog. The list grows with the page count (fixed row pitch), and a page
        // holds up to six rows of RowPitch, so adding an option or a page means adding a row or a name, not re-laying out.
        private const float SettingsListRowPitch = 110f;
        private const float SettingsRowPitch = 100f;
        private const float SettingsFrameBottom = 860f;
        private const float SettingsContentLeft = 586f;
        private const float SettingsContentRight = 1838f;
        private const float SettingsControlLeft = 930f;
        private const float SettingsRowTop = 266f;

        /// <summary>SettingScene: a list of five pages on the left, the chosen page's controls on the right (toy theme).</summary>
        private static void BuildSettingsScreen(UiView view, Transform canvas)
        {
            view.SettingsScreen = CreatePanel("SettingsScreen", canvas, Vector2.zero, Vector2.one, MenuTheme.Paper);
            Transform screen = view.SettingsScreen.transform;
            BuildThemeTopBar(screen, "SETTING", MenuTheme.Blue, out view.SettingsBackButton);
            BuildSettingsList(view, screen);
            BuildSettingsFrame(view, screen);

            view.SettingsPages = new[]
            {
                BuildGeneralPage(view, screen),
                BuildControlPage(view, screen),
                BuildAccountCodePage(view, screen),
                BuildCloudPage(view, screen)
            };

            MenuTheme.TopLeftRect(CatalogListLeft, CatalogListBottom - 48f, 1500f, CatalogListBottom, out Vector2 hintMin, out Vector2 hintMax);
            CreateText("SettingsKeyHint", screen, "고르기  W S 또는 위 아래 방향키      나가기  Esc", 22, FontStyle.Bold, TextAnchor.MiddleLeft,
                hintMin, hintMax, MenuTheme.MutedInk);

            // Buttons inside the settings screen must not take W/S/arrow navigation: those keys pick the page.
            foreach (Button button in view.SettingsScreen.GetComponentsInChildren<Button>(true))
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            for (int index = 1; index < view.SettingsPages.Length; index++)
            {
                view.SettingsPages[index].SetActive(false);
            }

            view.SettingsScreen.SetActive(false);
            ApplyPlatformLayout(view, GameSettingsService.ScreenControlsSupported);
        }

        private static void BuildSettingsList(UiView view, Transform screen)
        {
            int count = SettingsPresenter.PageCount;
            float listBottom = CatalogContentTop + 2f * MenuTheme.Border + 24f + count * SettingsListRowPitch;
            ThemeList list = BuildThemeList(screen, "SettingsList", "SettingsRow", count,
                CatalogListLeft, CatalogContentTop, CatalogListRight, listBottom, MenuTheme.Block);
            view.SettingsRows = list.Rows;
            view.SettingsRowBorders = list.Borders;
            view.SettingsRowFills = list.Fills;
            view.SettingsRowTags = list.Tags;
            view.SettingsRowNames = list.Names;
        }

        /// <summary>Ink frame with the blue page header on top of a white body (same frame as the catalog detail).</summary>
        private static void BuildSettingsFrame(UiView view, Transform screen)
        {
            MenuTheme.TopLeftRect(CatalogDetailLeft, CatalogContentTop, CatalogDetailRight, SettingsFrameBottom, out Vector2 frameMin, out Vector2 frameMax);
            GameObject frame = CreatePanel("SettingsFrame", screen, frameMin, frameMax, MenuTheme.Ink, MenuTheme.BlockRadius);
            frame.GetComponent<Image>().raycastTarget = false;
            float frameHeight = SettingsFrameBottom - CatalogContentTop;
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
            view.SettingsHeader = headerRect.gameObject.AddComponent<Image>();
            view.SettingsHeader.sprite = GetUiWhiteSprite();
            view.SettingsHeader.color = MenuTheme.Blue;
            view.SettingsHeader.raycastTarget = false;
            AddRoundedCorners(view.SettingsHeader, MenuTheme.BlockRadius - MenuTheme.Border);
            view.SettingsHeaderTitle = CreateText("Title", headerRect, "-", 34, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.02f, 0f), new Vector2(0.6f, 1f), MenuTheme.Ink);
            view.SettingsHeaderInfo = CreateText("Info", headerRect, "01 / 05", 24, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.4f, 0f), new Vector2(0.98f, 1f), MenuTheme.Ink);
        }

        /// <summary>A page: a transparent full-screen layer, so its children are placed in screen reference pixels.</summary>
        private static GameObject CreateSettingsPage(string name, Transform screen)
        {
            return CreateRect(name, screen, Vector2.zero, Vector2.one).gameObject;
        }

        private static float SettingsRowAt(int row) => SettingsRowTop + row * SettingsRowPitch;

        /// <summary>One row of a volume control: label, minus, the current percent, plus.</summary>
        private static TMP_Text BuildVolumeRow(
            GameObject page, string key, string label, string summary, float top, out Button down, out Button up)
        {
            PageLabel(page, key + "Label", label, top);
            down = PageButton(key + "Down", page, "-", 40, SettingsControlLeft, top, SettingsControlLeft + 120f, top + 80f, MenuTheme.Block);
            TMP_Text text = PageText(key + "Summary", page, summary, 30, TextAnchor.MiddleCenter,
                SettingsControlLeft + 140f, top, SettingsControlLeft + 540f, top + 80f, MenuTheme.Ink);
            up = PageButton(key + "Up", page, "+", 40, SettingsControlLeft + 560f, top, SettingsControlLeft + 680f, top + 80f, MenuTheme.Block);
            return text;
        }

        private static GameObject BuildGeneralPage(UiView view, Transform screen)
        {
            GameObject page = CreateSettingsPage("GeneralPage", screen);
            view.SettingsSummary = BuildVolumeRow(page, "Volume", "효과음 볼륨", SettingsLabelPresentation.Volume(PlayerAccountState.DefaultEffectsVolume),
                SettingsRowAt(0), out view.VolumeDownButton, out view.VolumeUpButton);

            float top = SettingsRowAt(1);
            PageLabel(page, "EffectsLabel", "효과음", top);
            view.EffectsToggleButton = PageButton("EffectsToggle", page, SettingsLabelPresentation.Effects(true), 28,
                SettingsControlLeft, top, SettingsControlLeft + 400f, top + 80f, MenuTheme.Block);

            view.MusicSummary = BuildVolumeRow(page, "MusicVolume", "배경음악 볼륨", SettingsLabelPresentation.MusicVolume(PlayerAccountState.DefaultMusicVolume),
                SettingsRowAt(2), out view.MusicVolumeDownButton, out view.MusicVolumeUpButton);

            // Always laid out (the UI prefab is built this way) and last on the page; ApplyPlatformLayout hides
            // the whole row on the web, so nothing below it has to move.
            top = SettingsRowAt(3);
            GameObject displayRow = CreateSettingsPage(SettingsDisplayRowName, page.transform);
            PageLabel(displayRow, "DisplayLabel", "창 / 해상도", top);
            view.FullscreenToggleButton = PageButton("FullscreenToggle", displayRow, SettingsLabelPresentation.Fullscreen(false), 26,
                SettingsControlLeft, top, SettingsControlLeft + 380f, top + 80f, MenuTheme.Block);
            view.ResolutionButton = PageButton("Resolution", displayRow,
                SettingsLabelPresentation.Resolution(SettingsLabelPresentation.DefaultResolutionLabel), 26,
                SettingsControlLeft + 400f, top, SettingsControlLeft + 780f, top + 80f, MenuTheme.Block);
            return page;
        }

        private static GameObject BuildControlPage(UiView view, Transform screen)
        {
            GameObject page = CreateSettingsPage("ControlPage", screen);
            float top = SettingsRowTop;
            view.ActionRightShiftButton = PageButton("ActionRightShift", page, "동작 A | NUMPAD 0", 28,
                SettingsContentLeft, top, SettingsContentLeft + 610f, top + 90f, MenuTheme.Block);
            view.ActionSpaceButton = PageButton("ActionSpace", page, "동작 B | SPACE", 28,
                SettingsContentLeft + 640f, top, SettingsContentRight, top + 90f, MenuTheme.Block);
            PageText("ActionKeyHint", page, "버튼을 누르고 새 키를 누르세요\nWASD·방향키·Esc는 동작 키로 쓸 수 없습니다", 24, TextAnchor.MiddleLeft,
                SettingsContentLeft, top + 120f, SettingsContentRight, top + 220f, MenuTheme.MutedInk).textWrappingMode = TextWrappingModes.Normal;
            view.ActionKeyFeedback = PageText("ActionKeyFeedback", page, string.Empty, 26, TextAnchor.MiddleCenter,
                SettingsContentLeft, top + 250f, SettingsContentRight, top + 320f, MenuTheme.Ink);
            return page;
        }

        private static GameObject BuildAccountCodePage(UiView view, Transform screen)
        {
            GameObject page = CreateSettingsPage("AccountCodePage", screen);
            float top = SettingsRowTop;
            MenuTheme.TopLeftRect(SettingsContentLeft, top, SettingsContentRight, top + 200f, out Vector2 codeMin, out Vector2 codeMax);
            view.AccountCodeInput = CreateThemeInputField("AccountCodeInput", page.transform, "MT6- 계정 코드", 24,
                codeMin, codeMax, TMP_InputField.ContentType.Standard, multiLine: true);
            view.AccountCodeInput.characterLimit = Multitask.Progress.AccountCodeCodec.MaxCodeLength;

            top += 224f;
            view.AccountCodeCopyButton = PageButton("AccountCodeCopy", page, "복사", 28,
                SettingsContentLeft, top, SettingsContentLeft + 300f, top + 80f, MenuTheme.Block);
            view.AccountCodePasteButton = PageButton("AccountCodePaste", page, "붙여넣기", 28,
                SettingsContentLeft + 320f, top, SettingsContentLeft + 620f, top + 80f, MenuTheme.Block);
            view.AccountCodeFeedback = PageText("AccountCodeFeedback", page, string.Empty, 26, TextAnchor.MiddleCenter,
                SettingsContentLeft, top + 110f, SettingsContentRight, top + 180f, MenuTheme.Ink);

            PageText("AccountCodeHint", page, "설정은 바꾸는 즉시 이 기기에 저장됩니다", 24, TextAnchor.MiddleLeft,
                SettingsContentLeft, top + 200f, SettingsContentRight, top + 260f, MenuTheme.MutedInk);

            // The one primary action of the screen sits at the bottom right of the body, like the catalog's practice button.
            view.AccountCodeApplyButton = PageButton("AccountCodeApply", page, "적용", 30,
                1518f, SettingsFrameBottom + 20f, CatalogDetailRight, SettingsFrameBottom + 110f, MenuTheme.PrimaryAction);
            return page;
        }

        private static GameObject BuildCloudPage(UiView view, Transform screen)
        {
            GameObject page = CreateSettingsPage("CloudPage", screen);
            float top = SettingsRowTop - 8f;
            view.CloudAccountStatus = PageText("CloudAccountStatus", page, CloudUserMessages.Guest, 26, TextAnchor.MiddleLeft,
                SettingsContentLeft, top, SettingsContentRight, top + 60f, MenuTheme.Ink);

            top += 86f;
            PageLabel(page, "EmailLabel", "이메일", top);
            MenuTheme.TopLeftRect(SettingsControlLeft - 150f, top, SettingsContentRight, top + 80f, out Vector2 emailMin, out Vector2 emailMax);
            view.CloudEmailInput = CreateThemeInputField("CloudEmailInput", page.transform, "이메일", 26,
                emailMin, emailMax, TMP_InputField.ContentType.EmailAddress, multiLine: false);

            top += 100f;
            PageLabel(page, "PasswordLabel", "비밀번호", top);
            MenuTheme.TopLeftRect(SettingsControlLeft - 150f, top, SettingsContentRight, top + 80f, out Vector2 passwordMin, out Vector2 passwordMax);
            view.CloudPasswordInput = CreateThemeInputField("CloudPasswordInput", page.transform, "비밀번호", 26,
                passwordMin, passwordMax, TMP_InputField.ContentType.Password, multiLine: false);

            top += 110f;
            view.CloudLoginButton = PageButton("CloudLogin", page, "로그인", 28,
                SettingsContentLeft, top, SettingsContentLeft + 280f, top + 80f, MenuTheme.Block);
            view.CloudLogoutButton = PageButton("CloudLogout", page, "로그아웃", 28,
                SettingsContentLeft + 300f, top, SettingsContentLeft + 580f, top + 80f, MenuTheme.Block);
            view.CloudRememberSessionButton = PageButton("CloudRememberSession", page, CloudUserMessages.RememberSession(false), 26,
                SettingsContentLeft + 600f, top, SettingsContentRight, top + 80f, MenuTheme.Block);

            view.CloudAccountFeedback = PageText("CloudAccountFeedback", page, string.Empty, 26, TextAnchor.MiddleCenter,
                SettingsContentLeft, top + 100f, SettingsContentRight, top + 170f, MenuTheme.Ink);
            PageText("CloudHint", page, "로그인 중이면 바꾸는 즉시 클라우드에도 올라갑니다", 24, TextAnchor.MiddleLeft,
                SettingsContentLeft, top + 200f, SettingsContentRight, top + 260f, MenuTheme.MutedInk);
            return page;
        }

        private static void PageLabel(GameObject page, string name, string label, float top)
        {
            PageText(name, page, label, 30, TextAnchor.MiddleLeft, SettingsContentLeft, top, SettingsControlLeft - 20f, top + 80f, MenuTheme.Ink)
                .fontStyle = FontStyles.Bold;
        }

        private static TMP_Text PageText(
            string name, GameObject page, string text, int fontSize, TextAnchor anchor,
            float left, float top, float right, float bottom, Color color)
        {
            MenuTheme.TopLeftRect(left, top, right, bottom, out Vector2 minimum, out Vector2 maximum);
            return CreateText(name, page.transform, text, fontSize, FontStyle.Bold, anchor, minimum, maximum, color);
        }

        private static Button PageButton(
            string name, GameObject page, string label, int fontSize,
            float left, float top, float right, float bottom, Color fill)
        {
            MenuTheme.TopLeftRect(left, top, right, bottom, out Vector2 minimum, out Vector2 maximum);
            return CreateThemeButton(name, page.transform, label, fontSize, minimum, maximum, fill);
        }

        /// <summary>
        /// SPEC §14: where the window/resolution row is unsupported (web), hide it. It is the last row of its page,
        /// so nothing has to move up. Works on factory-built UI and on the prefab; safe to call repeatedly.
        /// </summary>
        public static void ApplyPlatformLayout(UiView view, bool screenControlsSupported)
        {
            if (screenControlsSupported || view?.FullscreenToggleButton == null)
            {
                return;
            }

            Transform row = view.FullscreenToggleButton.transform.parent;
            if (row != null && row.name == SettingsDisplayRowName)
            {
                row.gameObject.SetActive(false);
                return;
            }

            view.FullscreenToggleButton.gameObject.SetActive(false);
            if (view.ResolutionButton != null) view.ResolutionButton.gameObject.SetActive(false);
        }
    }
}
