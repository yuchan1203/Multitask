using Multitask.Cloud;
using Multitask.Core;
using Multitask.Progress;
using Nobi.UiRoundedCorners;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Multitask.UI
{
    public sealed class M3UiView
    {
        public GameObject Root { get; internal set; }
        public GameObject IntroScreen { get; internal set; }
        public GameObject MainMenuScreen { get; internal set; }
        public GameObject DifficultyScreen { get; internal set; }
        public GameObject SessionScreen { get; internal set; }
        public GameObject ResultScreen { get; internal set; }
        public GameObject CatalogScreen { get; internal set; }
        public GameObject SettingsScreen { get; internal set; }
        public Button IntroContinueButton { get; internal set; }
        public Button StartButton { get; internal set; }
        public Button CatalogButton { get; internal set; }
        public Button SettingsButton { get; internal set; }
        public Button DifficultyBackButton { get; internal set; }
        public Button[] DifficultyButtons { get; internal set; }
        public Image HealthFill { get; internal set; }
        public MaskedFillBar HealthBar { get; internal set; }
        public TMP_Text HealthText { get; internal set; }
        public TMP_Text TimerText { get; internal set; }
        public TMP_Text PhaseText { get; internal set; }
        public TMP_Text InstructionText { get; internal set; }
        public TMP_Text InstructionKeyText { get; internal set; }
        public GameObject InstructionOverlay { get; internal set; }
        public GameObject[] SlotCovers { get; internal set; }
        public RectTransform[] SlotAreas { get; internal set; }
        public Image[] SlotPanels { get; internal set; }
        public SlotPanelFlash[] SlotFlashes { get; internal set; }
        public Color[] SlotBaseColors { get; internal set; }
        public TMP_Text[] SlotTitles { get; internal set; }
        public TMP_Text ResultTitle { get; internal set; }
        public TMP_Text ResultSummary { get; internal set; }
        public Button RetryButton { get; internal set; }
        public Button NewCombinationButton { get; internal set; }
        public Button ResultMenuButton { get; internal set; }
        public Button CatalogBackButton { get; internal set; }
        public TMP_Text CatalogDetailText { get; internal set; }
        public Button CatalogPreviousButton { get; internal set; }
        public Button CatalogNextButton { get; internal set; }
        public TMP_Text CombinationText { get; internal set; }
        public TMP_Text SettingsSummary { get; internal set; }
        public Button SettingsBackButton { get; internal set; }
        public Button VolumeDownButton { get; internal set; }
        public Button VolumeUpButton { get; internal set; }
        public Button EffectsToggleButton { get; internal set; }
        public Button ContrastToggleButton { get; internal set; }
        public Button FullscreenToggleButton { get; internal set; }
        public Button ResolutionButton { get; internal set; }
        public Button ActionRightShiftButton { get; internal set; }
        public Button ActionSpaceButton { get; internal set; }
        public TMP_InputField AccountCodeInput { get; internal set; }
        public Button AccountCodeCopyButton { get; internal set; }
        public Button AccountCodePasteButton { get; internal set; }
        public Button AccountCodeApplyButton { get; internal set; }
        public TMP_Text AccountCodeFeedback { get; internal set; }
        public TMP_Text CloudAccountStatus { get; internal set; }
        public TMP_InputField CloudEmailInput { get; internal set; }
        public TMP_InputField CloudPasswordInput { get; internal set; }
        public Button CloudLoginButton { get; internal set; }
        public Button CloudLogoutButton { get; internal set; }
        public Button CloudRememberSessionButton { get; internal set; }
        public TMP_Text CloudAccountFeedback { get; internal set; }
    }

    internal static class M3UiFactory
    {
        internal static readonly Color Background = Hex(0x000000FF);
        internal static readonly Color Panel = Hex(0x151D34FF);
        internal static readonly Color PanelLight = Hex(0x202B49FF);
        internal static readonly Color ButtonSecondary = Hex(0x3A4D78FF);

        /// <summary>
        /// 메뉴 버튼 기본 채움. 지그재그 줄무늬(#A8E5F7)보다 밝고 진해서 배경에 묻히지 않고,
        /// 어두운 테두리(#1A4E78)와 명도 차가 커서 테두리가 눈에 보인다.
        /// </summary>
        internal static readonly Color MenuButtonFill = Hex(0x58E1FFFF);

        /// <summary>
        /// 화면마다 주 동작 하나에만 쓰는 강조. 밝은 배경에서는 어두운 쪽이 오히려 튄다.
        /// </summary>
        internal static readonly Color MenuButtonAccent = Hex(0x3A4D78FF);
        internal static readonly Color SlotTitle = Color.black;
        internal static readonly Color ResultSuccessInk = Color.black;
        internal static readonly Color MenuInk = Hex(0x16324CFF);
        internal static readonly Color MenuTitle = Hex(0x0A5C8CFF);
        internal static readonly Color Cyan = Hex(0x58E1FFFF);
        internal static readonly Color Magenta = Hex(0xFF4FA3FF);
        internal static readonly Color Lime = Hex(0xA7F432FF);
        internal static readonly Color Orange = Hex(0xFFB648FF);
        internal static readonly Color Muted = Hex(0xA9B3CEFF);

        private const float ButtonCornerRadius = 18f;
        private const float ButtonBorderPixels = 5f;
        private const float CardCornerRadius = 26f;
        private const float CompactCornerRadius = 14f;
        private const string MenuZigzagResource = "UI/menu-zigzag-stripes";
        private static readonly Color ButtonBorder = Hex(0x1A4E78FF);
        private static readonly Color CardFill = Hex(0xF2FAFFF2);

        private const float SettingsCardLeft = 0.13f;
        private const float SettingsCardRight = 0.87f;
        private const float SettingsCardTop = 0.90f;
        private const float SettingsCardPadding = 0.018f;
        private const float SettingsSectionHeight = 0.026f;
        private const float SettingsRowHeight = 0.044f;
        private const float SettingsCodeHeight = 0.072f;
        private const float SettingsFeedbackHeight = 0.028f;
        private const float SettingsLabelGap = 0.005f;
        private const float SettingsRowGap = 0.006f;
        private const float SettingsSectionGap = 0.012f;

        private static Texture menuZigzagTexture;
        private static Sprite uiWhiteSprite;

        public static Sprite GetUiWhiteSprite()
        {
            if (uiWhiteSprite == null)
            {
                Texture2D texture = Texture2D.whiteTexture;
                uiWhiteSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }

            return uiWhiteSprite;
        }

        public static RectTransform CreateStretchRect(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static M3UiView Create(Transform owner, string milestoneLabel = "ORIGINAL PRESERVATION PORT", int implementedFamilyCount = 11, bool phase2Mode = true)
        {
            var view = new M3UiView();
            RectTransform canvas = CreateCanvas(owner);
            view.Root = canvas.gameObject;
            EnsureEventSystem(owner);

            view.IntroScreen = CreateScreen("IntroScreen", canvas, menuBackdrop: true);
            CreateText("LogoMulti", view.IntroScreen.transform, "MULTI", 116, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.60f), new Vector2(0.8f, 0.78f), MenuTitle);
            CreateText("LogoTask", view.IntroScreen.transform, "TASK", 116, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.43f), new Vector2(0.8f, 0.61f), MenuTitle);
            CreateText("Subtitle", view.IntroScreen.transform, $"CLASSIC REMAKE  |  {milestoneLabel}", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.44f), MenuInk);
            view.IntroContinueButton = CreateButton("IntroContinue", view.IntroScreen.transform, "W/A/S/D | 방향키 | NUMPAD 0 | SPACE로 시작", 26,
                new Vector2(0.34f, 0.18f), new Vector2(0.66f, 0.28f), Magenta);

            view.MainMenuScreen = CreateScreen("MainMenuScreen", canvas, menuBackdrop: true);
            CreateText("MenuTitle", view.MainMenuScreen.transform, "MULTI TASK", 76, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.7f), new Vector2(0.8f, 0.88f), MenuTitle);
            CreateText("MenuSubtitle", view.MainMenuScreen.transform, "네 개의 규칙을 동시에 버텨 보세요", 28, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.61f), new Vector2(0.8f, 0.69f), MenuInk);
            view.StartButton = CreateButton("StartButton", view.MainMenuScreen.transform, "게임 시작", 38,
                new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.54f), MenuButtonAccent);
            view.CatalogButton = CreateButton("CatalogButton", view.MainMenuScreen.transform, "게임 도감", 30,
                new Vector2(0.39f, phase2Mode ? 0.29f : 0.27f), new Vector2(0.61f, phase2Mode ? 0.39f : 0.37f), MenuButtonFill);
            view.SettingsButton = CreateButton("SettingsButton", view.MainMenuScreen.transform, "설정", 26,
                new Vector2(0.41f, 0.17f), new Vector2(0.59f, 0.25f), MenuButtonFill);
            view.SettingsButton.gameObject.SetActive(phase2Mode);
            CreateText("MenuHint", view.MainMenuScreen.transform, "난이도를 고른 뒤 게임별 표시 조작키를 사용하세요", 24, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.055f), new Vector2(0.82f, 0.135f), MenuInk);

            view.DifficultyScreen = CreateScreen("DifficultyScreen", canvas, menuBackdrop: true);
            CreateText("DifficultyTitle", view.DifficultyScreen.transform, "난이도 선택", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.83f), new Vector2(0.75f, 0.95f), MenuInk);
            view.DifficultyBackButton = CreateButton("DifficultyBack", view.DifficultyScreen.transform, "뒤로", 24,
                new Vector2(0.03f, 0.88f), new Vector2(0.15f, 0.95f), MenuButtonFill);
            view.DifficultyButtons = new Button[6];
            for (int index = 0; index < view.DifficultyButtons.Length; index++)
            {
                int column = index % 2;
                int row = index / 2;
                Vector2 minimum = new(0.18f + column * 0.34f, 0.58f - row * 0.20f);
                Vector2 maximum = minimum + new Vector2(0.30f, 0.17f);
                Color color = index switch
                {
                    0 => Lime,
                    1 => Cyan,
                    2 => Orange,
                    3 => Magenta,
                    4 => Hex(0xA675FFFF),
                    _ => PanelLight
                };
                view.DifficultyButtons[index] = CreateButton($"Difficulty{index + 1}", view.DifficultyScreen.transform, "-", 22, minimum, maximum, color);
            }
            view.CombinationText = CreateText("CombinationPreview", view.DifficultyScreen.transform,
                phase2Mode ? "조합 준비 중" : string.Empty, 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.19f, 0.08f), new Vector2(0.81f, 0.15f), MenuTitle);

            view.SessionScreen = CreateScreen("SessionScreen", canvas);
            GameObject header = CreatePanel("HudHeader", view.SessionScreen.transform,
                new Vector2(0f, SessionScreenLayout.HeaderMinY), Vector2.one, Hex(0x000000FF));
            view.PhaseText = CreateText("Phase", header.transform, "게임 1/4 준비", 24, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.1f), new Vector2(0.24f, 0.9f), Cyan);
            GameObject healthBackground = CreatePanel("HealthBackground", header.transform, new Vector2(0.34f, 0.15f), new Vector2(0.66f, 0.85f), PanelLight, CompactCornerRadius);
            view.HealthBar = MaskedFillBar.CreateHorizontal(
                healthBackground.transform,
                new Vector2(0.015f, 0.1f),
                new Vector2(0.985f, 0.9f),
                Lime,
                CompactCornerRadius);
            view.HealthFill = view.HealthBar.Fill;
            view.HealthText = CreateText("HealthText", healthBackground.transform, "HP 100 / 100", 18, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Color.white);
            view.HealthText.transform.SetAsLastSibling();
            view.TimerText = CreateText("Timer", header.transform, "10.0 s", 28, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.74f, 0.08f), new Vector2(0.97f, 0.92f), Orange);
            GameObject grid = CreatePanel("GameGrid", view.SessionScreen.transform, SessionScreenLayout.GridMin, SessionScreenLayout.GridMax, Background);
            view.SlotAreas = new RectTransform[4];
            view.SlotPanels = new Image[4];
            view.SlotFlashes = new SlotPanelFlash[4];
            view.SlotBaseColors = new Color[4];
            view.SlotTitles = new TMP_Text[4];
            view.SlotCovers = new GameObject[4];
            Color[] slotColors = { Hex(0x17243CFF), Hex(0x2A1834FF), Hex(0x193128FF), Hex(0x382A18FF) };
            for (int index = 0; index < 4; index++)
            {
                SessionScreenLayout.GetSlotBounds(index, out Vector2 slotMin, out Vector2 slotMax);
                GameObject slot = CreatePanel($"Slot{index + 1}", grid.transform, slotMin, slotMax, slotColors[index], 0f);
                view.SlotPanels[index] = slot.GetComponent<Image>();
                view.SlotBaseColors[index] = slotColors[index];
                view.SlotAreas[index] = CreateRect("PlayArea", slot.transform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.84f));
                Image playAreaFill = view.SlotAreas[index].gameObject.AddComponent<Image>();
                playAreaFill.sprite = GetUiWhiteSprite();
                playAreaFill.color = slotColors[index];
                playAreaFill.raycastTarget = false;
                view.SlotTitles[index] = CreateText("Title", slot.transform, $"SLOT {index + 1}", 23, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0.035f, 0.87f), new Vector2(0.965f, 0.98f), SlotTitle);
                view.SlotTitles[index].raycastTarget = false;
                view.SlotTitles[index].transform.SetAsLastSibling();
                view.SlotCovers[index] = CreatePanel($"SlotCover{index + 1}", slot.transform,
                    new Vector2(-0.014f, -0.014f), new Vector2(1.014f, 1.014f), Hex(0x000000FF), 0f);
                view.SlotCovers[index].transform.SetAsLastSibling();
                SlotPanelFlash flash = slot.AddComponent<SlotPanelFlash>();
                flash.Configure(index, view.SlotPanels[index], playAreaFill, view.SlotTitles[index], view.SlotBaseColors[index]);
                view.SlotFlashes[index] = flash;
            }
            view.InstructionOverlay = CreatePanel("InstructionOverlay", view.SessionScreen.transform, new Vector2(0.25f, 0.37f), new Vector2(0.75f, 0.64f), Hex(0x080C17F0), CardCornerRadius);
            view.InstructionText = CreateText("Instruction", view.InstructionOverlay.transform, "게임 준비", 29, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.31f), new Vector2(0.94f, 0.94f), Color.white);
            GameObject instructionKeycap = CreatePanel("InstructionKeycap", view.InstructionOverlay.transform,
                new Vector2(0.34f, 0.07f), new Vector2(0.66f, 0.30f), ButtonSecondary, CompactCornerRadius);
            view.InstructionKeyText = CreateText("Key", instructionKeycap.transform, "NUMPAD 0", 26, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), Cyan);

            view.ResultScreen = CreateScreen("ResultScreen", canvas, menuBackdrop: true);
            view.ResultTitle = CreateText("ResultTitle", view.ResultScreen.transform, "성공!", 82, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.58f), new Vector2(0.8f, 0.78f), ResultSuccessInk);
            view.ResultSummary = CreateText("ResultSummary", view.ResultScreen.transform, "멀티태스킹 완료", 27, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.45f), new Vector2(0.8f, 0.58f), MenuInk);
            view.RetryButton = CreateButton("Retry", view.ResultScreen.transform, "다시 도전", 30,
                new Vector2(0.31f, 0.27f), new Vector2(0.49f, 0.38f), MenuButtonAccent);
            view.NewCombinationButton = null;
            view.ResultMenuButton = CreateButton("ResultMenu", view.ResultScreen.transform, "메인 메뉴", 30,
                new Vector2(0.51f, 0.27f), new Vector2(0.69f, 0.38f), MenuButtonFill);

            view.CatalogScreen = CreateScreen("CatalogScreen", canvas, menuBackdrop: true);
            CreateText("CatalogTitle", view.CatalogScreen.transform, "게임 도감", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.84f), new Vector2(0.7f, 0.95f), MenuInk);
            view.CatalogBackButton = CreateButton("CatalogBack", view.CatalogScreen.transform, "메인 메뉴", 22,
                new Vector2(0.03f, 0.88f), new Vector2(0.17f, 0.95f), MenuButtonFill);
            string catalogBody = implementedFamilyCount >= 11
                ? "01 / 11  피하기\n\n조작  방향키 또는 W S\n목표  날아오는 물체를 피해 HP를 지키세요\n위험  작은 투사체와 큰 투사체의 속도가 다릅니다"
                : $"구현 완료 | {implementedFamilyCount}/11\n\n피하기 | 클릭 | 칸피하기 | 점프 | 날기 | 칸피하기XY\n\n나머지 게임은 다음 구현 파동에서 추가됩니다";
            view.CatalogDetailText = CreateText("CatalogDetail", view.CatalogScreen.transform, catalogBody,
                31, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0.22f, 0.27f), new Vector2(0.78f, 0.75f), MenuInk);
            view.CatalogPreviousButton = CreateButton("CatalogPrevious", view.CatalogScreen.transform, "이전", 23,
                new Vector2(0.25f, 0.18f), new Vector2(0.40f, 0.25f), MenuButtonFill);
            view.CatalogNextButton = CreateButton("CatalogNext", view.CatalogScreen.transform, "다음", 23,
                new Vector2(0.60f, 0.18f), new Vector2(0.75f, 0.25f), MenuButtonFill);
            view.CatalogPreviousButton.gameObject.SetActive(phase2Mode);
            view.CatalogNextButton.gameObject.SetActive(phase2Mode);
            CreateText("CatalogBadge", view.CatalogScreen.transform, $"{implementedFamilyCount} / 11 IMPLEMENTED", 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.15f), MenuTitle);

            BuildSettingsScreen(view, canvas);
            return view;
        }

        private static void BuildSettingsScreen(M3UiView view, Transform canvas)
        {
            view.SettingsScreen = CreateScreen("SettingsScreen", canvas, menuBackdrop: true);
            Transform screen = view.SettingsScreen.transform;

            CreateText("SettingsTitle", screen, "설정", 44, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.91f), new Vector2(0.7f, 0.98f), MenuInk);
            view.SettingsBackButton = CreateButton("SettingsBack", screen, "메인 메뉴", 20,
                new Vector2(0.03f, 0.90f), new Vector2(0.17f, 0.97f), MenuButtonFill);

            RowStack rows = new(SettingsCardTop - SettingsCardPadding);

            CreateSectionLabel("SectionSound", screen, "소리", rows.Take(SettingsSectionHeight, SettingsLabelGap));

            UiRow volumeRow = rows.Take(SettingsRowHeight, SettingsRowGap);
            view.VolumeDownButton = CreateButton("VolumeDown", screen, "효과음 -", 22,
                volumeRow.Min(0.19f), volumeRow.Max(0.35f), MenuButtonFill);
            view.SettingsSummary = CreateText("SettingsSummary", screen, SettingsLabelPresentation.Volume(1f), 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                volumeRow.Min(0.37f), volumeRow.Max(0.63f), MenuTitle);
            view.VolumeUpButton = CreateButton("VolumeUp", screen, "효과음 +", 22,
                volumeRow.Min(0.65f), volumeRow.Max(0.81f), MenuButtonFill);

            UiRow effectsRow = rows.Take(SettingsRowHeight, SettingsSectionGap);
            view.EffectsToggleButton = CreateButton("EffectsToggle", screen, SettingsLabelPresentation.Effects(true), 22,
                effectsRow.Min(0.19f), effectsRow.Max(0.81f), MenuButtonFill);

            CreateSectionLabel("SectionScreen", screen, "화면", rows.Take(SettingsSectionHeight, SettingsLabelGap));

            bool screenControls = GameSettingsService.ScreenControlsSupported;

            UiRow contrastRow = rows.Take(SettingsRowHeight, screenControls ? SettingsRowGap : SettingsSectionGap);
            view.ContrastToggleButton = CreateButton("ContrastToggle", screen, SettingsLabelPresentation.Contrast(false), 22,
                contrastRow.Min(0.19f), contrastRow.Max(0.81f), MenuButtonFill);

            // 감춘 행은 자리를 소비하지 않는다. 버튼 자체는 만들어 두어 뷰 참조와 이벤트 연결이 끊기지 않게 한다.
            UiRow displayRow = screenControls ? rows.Take(SettingsRowHeight, SettingsSectionGap) : contrastRow;
            view.FullscreenToggleButton = CreateButton("FullscreenToggle", screen, SettingsLabelPresentation.Fullscreen(false), 20,
                displayRow.Min(0.19f), displayRow.Max(0.48f), MenuButtonFill);
            view.ResolutionButton = CreateButton("Resolution", screen,
                SettingsLabelPresentation.Resolution(SettingsLabelPresentation.DefaultResolutionLabel), 20,
                displayRow.Min(0.52f), displayRow.Max(0.81f), MenuButtonFill);
            view.FullscreenToggleButton.gameObject.SetActive(screenControls);
            view.ResolutionButton.gameObject.SetActive(screenControls);

            CreateSectionLabel("SectionControl", screen, "조작", rows.Take(SettingsSectionHeight, SettingsLabelGap));

            UiRow actionRow = rows.Take(SettingsRowHeight, SettingsSectionGap);
            view.ActionRightShiftButton = CreateButton("ActionRightShift", screen, "동작 A | NUMPAD 0", 18,
                actionRow.Min(0.19f), actionRow.Max(0.48f), MenuButtonFill);
            view.ActionSpaceButton = CreateButton("ActionSpace", screen, "동작 B | SPACE", 18,
                actionRow.Min(0.52f), actionRow.Max(0.81f), MenuButtonFill);

            CreateSectionLabel("SectionAccount", screen, "계정 코드", rows.Take(SettingsSectionHeight, SettingsLabelGap));

            UiRow codeRow = rows.Take(SettingsCodeHeight, SettingsRowGap);
            view.AccountCodeInput = CreateAccountCodeField("AccountCodeInput", screen,
                codeRow.Min(0.19f), codeRow.Max(0.81f));

            UiRow codeButtonRow = rows.Take(SettingsRowHeight, SettingsLabelGap);
            view.AccountCodeCopyButton = CreateButton("AccountCodeCopy", screen, "복사", 18,
                codeButtonRow.Min(0.19f), codeButtonRow.Max(0.37f), MenuButtonFill);
            view.AccountCodePasteButton = CreateButton("AccountCodePaste", screen, "붙여넣기", 18,
                codeButtonRow.Min(0.41f), codeButtonRow.Max(0.59f), MenuButtonFill);
            view.AccountCodeApplyButton = CreateButton("AccountCodeApply", screen, "적용", 18,
                codeButtonRow.Min(0.63f), codeButtonRow.Max(0.81f), MenuButtonAccent);

            UiRow feedbackRow = rows.Take(SettingsFeedbackHeight, SettingsSectionGap);
            view.AccountCodeFeedback = CreateText("AccountCodeFeedback", screen, string.Empty, 16, FontStyle.Normal, TextAnchor.MiddleCenter,
                feedbackRow.Min(0.17f), feedbackRow.Max(0.83f), MenuInk);

            CreateSectionLabel("SectionCloud", screen, "bluepixel 계정", rows.Take(SettingsSectionHeight, SettingsLabelGap));

            UiRow cloudStatusRow = rows.Take(SettingsFeedbackHeight, SettingsRowGap);
            view.CloudAccountStatus = CreateText("CloudAccountStatus", screen, CloudUserMessages.Guest, 16, FontStyle.Normal, TextAnchor.MiddleCenter,
                cloudStatusRow.Min(0.17f), cloudStatusRow.Max(0.83f), MenuInk);

            UiRow emailRow = rows.Take(SettingsRowHeight, SettingsRowGap);
            view.CloudEmailInput = CreateSingleLineField("CloudEmailInput", screen, "이메일",
                emailRow.Min(0.19f), emailRow.Max(0.81f), TMP_InputField.ContentType.EmailAddress);

            UiRow passwordRow = rows.Take(SettingsRowHeight, SettingsRowGap);
            view.CloudPasswordInput = CreateSingleLineField("CloudPasswordInput", screen, "비밀번호",
                passwordRow.Min(0.19f), passwordRow.Max(0.81f), TMP_InputField.ContentType.Password);

            UiRow cloudButtonRow = rows.Take(SettingsRowHeight, SettingsLabelGap);
            view.CloudLoginButton = CreateButton("CloudLogin", screen, "로그인", 18,
                cloudButtonRow.Min(0.19f), cloudButtonRow.Max(0.39f), MenuButtonFill);
            view.CloudLogoutButton = CreateButton("CloudLogout", screen, "로그아웃", 18,
                cloudButtonRow.Min(0.42f), cloudButtonRow.Max(0.61f), MenuButtonFill);
            view.CloudRememberSessionButton = CreateButton("CloudRememberSession", screen,
                CloudUserMessages.RememberSession(false), 18,
                cloudButtonRow.Min(0.64f), cloudButtonRow.Max(0.81f), MenuButtonFill);

            UiRow cloudFeedbackRow = rows.Take(SettingsFeedbackHeight, 0f);
            view.CloudAccountFeedback = CreateText("CloudAccountFeedback", screen, string.Empty, 16, FontStyle.Normal, TextAnchor.MiddleCenter,
                cloudFeedbackRow.Min(0.17f), cloudFeedbackRow.Max(0.83f), MenuInk);

            CreateText("SettingsHelp", screen, "설정은 자동 저장됩니다 | ESC로 돌아가기", 16, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.005f), new Vector2(0.82f, 0.045f), MenuInk);

            RectTransform card = CreateCard("SettingsCard", screen,
                new Vector2(SettingsCardLeft, rows.Bottom - SettingsCardPadding),
                new Vector2(SettingsCardRight, SettingsCardTop));
            card.SetSiblingIndex(1);

            view.SettingsScreen.SetActive(false);
        }

        private static void CreateSectionLabel(string name, Transform parent, string label, UiRow row)
        {
            CreateText(name, parent, label, 20, FontStyle.Bold, TextAnchor.MiddleLeft,
                row.Min(0.17f), row.Max(0.83f), MenuTitle);
        }

        private static RectTransform CreateCard(string name, Transform parent, Vector2 minimum, Vector2 maximum)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, ButtonBorder, CardCornerRadius);
            RectTransform fillRect = CreateRect("Fill", root.transform, Vector2.zero, Vector2.one);
            fillRect.offsetMin = new Vector2(ButtonBorderPixels, ButtonBorderPixels);
            fillRect.offsetMax = new Vector2(-ButtonBorderPixels, -ButtonBorderPixels);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = GetUiWhiteSprite();
            fill.color = CardFill;
            fill.raycastTarget = false;
            AddRoundedCorners(fill, Mathf.Max(8f, CardCornerRadius - ButtonBorderPixels * 1.4f));
            return root.GetComponent<RectTransform>();
        }

        public static Image CreateRuntimeImage(string name, Transform parent, Vector2 size, Color color)
        {
            GameObject gameObject = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            Image image = gameObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TMP_Text CreateRuntimeText(string name, Transform parent, string value, int fontSize, Vector2 minimum, Vector2 maximum, Color color)
        {
            return CreateText(name, parent, value, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, minimum, maximum, color);
        }

        private static RectTransform CreateCanvas(Transform owner)
        {
            GameObject root = new("MultitaskRuntimeUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(owner, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return root.GetComponent<RectTransform>();
        }

        private static void EnsureEventSystem(Transform owner)
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(owner, false);
        }

        private static GameObject CreateScreen(string name, Transform parent, bool menuBackdrop = false)
        {
            GameObject screen = CreatePanel(name, parent, Vector2.zero, Vector2.one, menuBackdrop ? Color.clear : Background);
            if (menuBackdrop)
            {
                AddMenuZigzag(screen.transform);
            }

            return screen;
        }

        private static Texture LoadMenuZigzagTexture()
        {
            if (menuZigzagTexture != null)
            {
                return menuZigzagTexture;
            }

            Sprite sprite = Resources.Load<Sprite>(MenuZigzagResource);
            Texture loaded = sprite != null ? sprite.texture : Resources.Load<Texture2D>(MenuZigzagResource);
            if (loaded == null)
            {
                return null;
            }

            Texture runtime = Object.Instantiate(loaded);
            runtime.wrapMode = TextureWrapMode.Repeat;
            runtime.filterMode = FilterMode.Bilinear;
            runtime.hideFlags = HideFlags.HideAndDontSave;
            runtime.name = loaded.name + "-repeat";
            menuZigzagTexture = runtime;
            return menuZigzagTexture;
        }

        private static void AddMenuZigzag(Transform screen)
        {
            RectTransform rect = CreateRect("MenuZigzag", screen, Vector2.zero, Vector2.one);
            rect.SetAsFirstSibling();
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;
            Texture texture = LoadMenuZigzagTexture();
            if (texture != null)
            {
                image.texture = texture;
            }
            else
            {
                image.color = Hex(0xA8E5F7FF);
            }

            image.uvRect = new Rect(0f, 0f, 7f, 7f);
            MenuZigzagMotion motion = rect.gameObject.AddComponent<MenuZigzagMotion>();
            motion.Bind(image);
        }

        private static GameObject CreatePanel(
            string name,
            Transform parent,
            Vector2 minimum,
            Vector2 maximum,
            Color color,
            float cornerRadius = 0f)
        {
            RectTransform rect = CreateRect(name, parent, minimum, maximum);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            AddRoundedCorners(image, cornerRadius);
            return rect.gameObject;
        }

        private static Image CreateImage(string name, Transform parent, Vector2 minimum, Vector2 maximum, Color color)
        {
            RectTransform rect = CreateRect(name, parent, minimum, maximum);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string value,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Vector2 minimum,
            Vector2 maximum,
            Color color)
        {
            RectTransform rect = CreateRect(name, parent, minimum, maximum);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = RuntimeFontProvider.Font;
            text.text = RuntimeFontProvider.FormatForDisplay(value);
            text.fontSize = fontSize;
            text.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
            text.alignment = ConvertAlignment(alignment);
            text.color = color;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(10, fontSize / 2);
            text.fontSizeMax = fontSize;
            text.richText = true;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, int fontSize, Vector2 minimum, Vector2 maximum, Color color)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, ButtonBorder, ButtonCornerRadius);
            RectTransform fillRect = CreateRect("Fill", root.transform, Vector2.zero, Vector2.one);
            fillRect.offsetMin = new Vector2(ButtonBorderPixels, ButtonBorderPixels);
            fillRect.offsetMax = new Vector2(-ButtonBorderPixels, -ButtonBorderPixels);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = GetUiWhiteSprite();
            fill.color = color;
            fill.raycastTarget = false;
            AddRoundedCorners(fill, Mathf.Max(8f, ButtonCornerRadius - ButtonBorderPixels * 1.4f));
            Button button = root.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.88f, 0.96f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            CreateText("Label", root.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), color.grayscale > 0.55f ? Background : Color.white);
            return button;
        }

        private static TMP_InputField CreateAccountCodeField(string name, Transform parent, Vector2 minimum, Vector2 maximum)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, PanelLight, CompactCornerRadius);
            TMP_InputField input = root.AddComponent<TMP_InputField>();
            TMP_Text text = CreateText("Text", root.transform, string.Empty, 16, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Color.white);
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.TopLeft;
            TMP_Text placeholder = CreateText("Placeholder", root.transform, "MT6- 계정 코드", 18, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), Muted);
            input.textViewport = text.rectTransform;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.characterLimit = AccountCodeCodec.MaxCodeLength;
            input.contentType = TMP_InputField.ContentType.Standard;
            return input;
        }

        private static TMP_InputField CreateSingleLineField(
            string name,
            Transform parent,
            string placeholder,
            Vector2 minimum,
            Vector2 maximum,
            TMP_InputField.ContentType contentType)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, PanelLight, CompactCornerRadius);
            TMP_InputField input = root.AddComponent<TMP_InputField>();
            TMP_Text text = CreateText("Text", root.transform, string.Empty, 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), Color.white);
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            TMP_Text placeholderText = CreateText("Placeholder", root.transform, placeholder, 18, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), Muted);
            input.textViewport = text.rectTransform;
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 128;
            input.contentType = contentType;
            return input;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, Vector2 minimum, Vector2 maximum)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, PanelLight, CompactCornerRadius);
            TMP_InputField input = root.AddComponent<TMP_InputField>();
            TMP_Text text = CreateText("Text", root.transform, string.Empty, 28, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Color.white);
            TMP_Text placeholder = CreateText("Placeholder", root.transform, "4자리 코드", 24, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Muted);
            input.textViewport = text.rectTransform;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 4;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            return input;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 minimum, Vector2 maximum)
        {
            GameObject gameObject = new(name, typeof(RectTransform));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static void AddRoundedCorners(Image image, float radius)
        {
            if (radius <= 0f)
            {
                return;
            }

            ImageWithRoundedCorners roundedCorners = image.gameObject.AddComponent<ImageWithRoundedCorners>();
            roundedCorners.radius = radius;
            roundedCorners.Validate();
            roundedCorners.Refresh();
        }

        private static TextAlignmentOptions ConvertAlignment(TextAnchor alignment)
        {
            return alignment switch
            {
                TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
                TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
                _ => TextAlignmentOptions.Center
            };
        }

        private static Color Hex(uint rgba)
        {
            return new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }

        private readonly struct UiRow
        {
            private readonly float bottom;
            private readonly float top;

            public UiRow(float bottom, float top)
            {
                this.bottom = bottom;
                this.top = top;
            }

            public Vector2 Min(float x) => new(x, bottom);

            public Vector2 Max(float x) => new(x, top);
        }

        /// <summary>
        /// 설정 화면의 행을 위에서 아래로 쌓는다. 건너뛴 행은 세로 자리를 소비하지 않으므로
        /// 플랫폼에 따라 감춘 행이 빈칸으로 남지 않는다.
        /// </summary>
        private sealed class RowStack
        {
            private float cursor;

            public RowStack(float top)
            {
                cursor = top;
                Bottom = top;
            }

            public float Bottom { get; private set; }

            public UiRow Take(float height, float gapAfter)
            {
                float rowTop = cursor;
                Bottom = rowTop - height;
                cursor = Bottom - gapAfter;
                return new UiRow(Bottom, rowTop);
            }
        }
    }
}
