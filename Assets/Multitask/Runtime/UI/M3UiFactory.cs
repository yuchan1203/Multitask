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
        public GameObject UnlockPanel { get; internal set; }
        public TMP_InputField UnlockInput { get; internal set; }
        public TMP_Text UnlockFeedback { get; internal set; }
        public Button UnlockSubmitButton { get; internal set; }
        public Button UnlockCancelButton { get; internal set; }
        public Image HealthFill { get; internal set; }
        public TMP_Text HealthText { get; internal set; }
        public TMP_Text TimerText { get; internal set; }
        public TMP_Text PhaseText { get; internal set; }
        public TMP_Text InstructionText { get; internal set; }
        public TMP_Text InstructionKeyText { get; internal set; }
        public GameObject InstructionOverlay { get; internal set; }
        public RectTransform[] SlotAreas { get; internal set; }
        public TMP_Text[] SlotTitles { get; internal set; }
        public TMP_Text ResultTitle { get; internal set; }
        public TMP_Text ResultSummary { get; internal set; }
        public GameObject FinalCodePanel { get; internal set; }
        public TMP_Text FinalCodeText { get; internal set; }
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
    }

    internal static class M3UiFactory
    {
        internal static readonly Color Background = Hex(0x0B1020FF);
        internal static readonly Color Panel = Hex(0x151D34FF);
        internal static readonly Color PanelLight = Hex(0x202B49FF);
        internal static readonly Color Cyan = Hex(0x58E1FFFF);
        internal static readonly Color Magenta = Hex(0xFF4FA3FF);
        internal static readonly Color Lime = Hex(0xA7F432FF);
        internal static readonly Color Orange = Hex(0xFFB648FF);
        internal static readonly Color Muted = Hex(0xA9B3CEFF);

        private const float ButtonCornerRadius = 18f;
        private const float CardCornerRadius = 26f;
        private const float CompactCornerRadius = 14f;

        public static M3UiView Create(Transform owner, string milestoneLabel = "ORIGINAL PRESERVATION PORT", int implementedFamilyCount = 11, bool phase2Mode = true)
        {
            var view = new M3UiView();
            RectTransform canvas = CreateCanvas(owner);
            view.Root = canvas.gameObject;
            EnsureEventSystem(owner);

            view.IntroScreen = CreateScreen("IntroScreen", canvas);
            CreateText("LogoMulti", view.IntroScreen.transform, "MULTI", 116, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.60f), new Vector2(0.8f, 0.78f), Cyan);
            CreateText("LogoTask", view.IntroScreen.transform, "TASK", 116, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.43f), new Vector2(0.8f, 0.61f), Cyan);
            CreateText("Subtitle", view.IntroScreen.transform, $"CLASSIC REMAKE  |  {milestoneLabel}", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.44f), Muted);
            view.IntroContinueButton = CreateButton("IntroContinue", view.IntroScreen.transform, "W/A/S/D | 방향키 | RIGHT SHIFT로 시작", 26,
                new Vector2(0.34f, 0.18f), new Vector2(0.66f, 0.28f), Magenta);

            view.MainMenuScreen = CreateScreen("MainMenuScreen", canvas);
            CreateText("MenuTitle", view.MainMenuScreen.transform, "MULTI TASK", 76, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.7f), new Vector2(0.8f, 0.88f), Cyan);
            CreateText("MenuSubtitle", view.MainMenuScreen.transform, "네 개의 규칙을 동시에 버텨 보세요", 28, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.61f), new Vector2(0.8f, 0.69f), Muted);
            view.StartButton = CreateButton("StartButton", view.MainMenuScreen.transform, "게임 시작", 38,
                new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.54f), Cyan);
            view.CatalogButton = CreateButton("CatalogButton", view.MainMenuScreen.transform, "게임 도감", 30,
                new Vector2(0.39f, phase2Mode ? 0.29f : 0.27f), new Vector2(0.61f, phase2Mode ? 0.39f : 0.37f), PanelLight);
            view.SettingsButton = CreateButton("SettingsButton", view.MainMenuScreen.transform, "설정", 26,
                new Vector2(0.41f, 0.17f), new Vector2(0.59f, 0.25f), PanelLight);
            view.SettingsButton.gameObject.SetActive(phase2Mode);
            CreateText("MenuHint", view.MainMenuScreen.transform, "난이도를 고른 뒤 게임별 표시 조작키를 사용하세요", 24, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.055f), new Vector2(0.82f, 0.135f), Muted);

            view.DifficultyScreen = CreateScreen("DifficultyScreen", canvas);
            CreateText("DifficultyTitle", view.DifficultyScreen.transform, "난이도 선택", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.83f), new Vector2(0.75f, 0.95f), Color.white);
            view.DifficultyBackButton = CreateButton("DifficultyBack", view.DifficultyScreen.transform, "뒤로", 24,
                new Vector2(0.03f, 0.88f), new Vector2(0.15f, 0.95f), PanelLight);
            view.DifficultyButtons = new Button[6];
            for (int index = 0; index < view.DifficultyButtons.Length; index++)
            {
                int column = index % 2;
                int row = index / 2;
                Vector2 minimum = new(0.18f + column * 0.34f, 0.61f - row * 0.2f);
                Vector2 maximum = minimum + new Vector2(0.30f, 0.14f);
                Color color = index switch
                {
                    0 => Lime,
                    1 => Cyan,
                    2 => Orange,
                    3 => Magenta,
                    4 => Hex(0xA675FFFF),
                    _ => PanelLight
                };
                view.DifficultyButtons[index] = CreateButton($"Difficulty{index + 1}", view.DifficultyScreen.transform, "-", 29, minimum, maximum, color);
            }
            view.CombinationText = CreateText("CombinationPreview", view.DifficultyScreen.transform,
                phase2Mode ? "조합 준비 중" : string.Empty, 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.19f, 0.08f), new Vector2(0.81f, 0.15f), Cyan);
            view.UnlockPanel = CreatePanel("UnlockPanel", view.DifficultyScreen.transform, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f), Hex(0x0B1020F2), CardCornerRadius);
            CreateText("UnlockTitle", view.UnlockPanel.transform, "FINAL 난이도 잠금 해제", 32, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.9f), Color.white);
            CreateText("UnlockHelp", view.UnlockPanel.transform, "VERY HARD 클리어 코드 4자리를 입력하세요", 21, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.57f), new Vector2(0.92f, 0.7f), Muted);
            view.UnlockInput = CreateInputField("UnlockInput", view.UnlockPanel.transform, new Vector2(0.22f, 0.39f), new Vector2(0.78f, 0.55f));
            view.UnlockFeedback = CreateText("UnlockFeedback", view.UnlockPanel.transform, string.Empty, 20, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.1f, 0.29f), new Vector2(0.9f, 0.39f), Magenta);
            view.UnlockSubmitButton = CreateButton("UnlockSubmit", view.UnlockPanel.transform, "확인", 22,
                new Vector2(0.2f, 0.09f), new Vector2(0.47f, 0.25f), Cyan);
            view.UnlockCancelButton = CreateButton("UnlockCancel", view.UnlockPanel.transform, "취소", 22,
                new Vector2(0.53f, 0.09f), new Vector2(0.8f, 0.25f), PanelLight);

            view.SessionScreen = CreateScreen("SessionScreen", canvas);
            GameObject header = CreatePanel("HudHeader", view.SessionScreen.transform, new Vector2(0f, 0.88f), Vector2.one, Hex(0x10172AFF));
            view.PhaseText = CreateText("Phase", header.transform, "게임 1/4 준비", 27, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.15f), new Vector2(0.24f, 0.85f), Cyan);
            GameObject healthBackground = CreatePanel("HealthBackground", header.transform, new Vector2(0.25f, 0.27f), new Vector2(0.59f, 0.73f), PanelLight, CompactCornerRadius);
            view.HealthFill = CreateImage("HealthFill", healthBackground.transform, new Vector2(0.015f, 0.1f), new Vector2(0.985f, 0.9f), Lime);
            view.HealthFill.type = Image.Type.Filled;
            view.HealthFill.fillMethod = Image.FillMethod.Horizontal;
            view.HealthText = CreateText("HealthText", healthBackground.transform, "HP 100 / 100", 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Color.white);
            view.TimerText = CreateText("Timer", header.transform, "10.0 s", 32, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.74f, 0.1f), new Vector2(0.97f, 0.9f), Orange);
            GameObject grid = CreatePanel("GameGrid", view.SessionScreen.transform, new Vector2(0.018f, 0.025f), new Vector2(0.982f, 0.865f), Background);
            view.SlotAreas = new RectTransform[4];
            view.SlotTitles = new TMP_Text[4];
            Vector2[] slotMin = { new(0f, 0.515f), new(0.507f, 0.515f), new(0f, 0f), new(0.507f, 0f) };
            Vector2[] slotMax = { new(0.493f, 1f), new(1f, 1f), new(0.493f, 0.485f), new(1f, 0.485f) };
            Color[] slotColors = { Hex(0x17243CFF), Hex(0x2A1834FF), Hex(0x193128FF), Hex(0x382A18FF) };
            for (int index = 0; index < 4; index++)
            {
                GameObject slot = CreatePanel($"Slot{index + 1}", grid.transform, slotMin[index], slotMax[index], slotColors[index], CardCornerRadius);
                view.SlotTitles[index] = CreateText("Title", slot.transform, $"SLOT {index + 1}", 23, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0.035f, 0.87f), new Vector2(0.965f, 0.98f), Color.white);
                view.SlotAreas[index] = CreateRect("PlayArea", slot.transform, new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.855f));
            }
            view.InstructionOverlay = CreatePanel("InstructionOverlay", view.SessionScreen.transform, new Vector2(0.25f, 0.37f), new Vector2(0.75f, 0.64f), Hex(0x080C17F0), CardCornerRadius);
            view.InstructionText = CreateText("Instruction", view.InstructionOverlay.transform, "게임 준비", 29, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.31f), new Vector2(0.94f, 0.94f), Color.white);
            GameObject instructionKeycap = CreatePanel("InstructionKeycap", view.InstructionOverlay.transform,
                new Vector2(0.34f, 0.07f), new Vector2(0.66f, 0.30f), PanelLight, CompactCornerRadius);
            view.InstructionKeyText = CreateText("Key", instructionKeycap.transform, "R SHIFT", 26, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), Cyan);

            view.ResultScreen = CreateScreen("ResultScreen", canvas);
            view.ResultTitle = CreateText("ResultTitle", view.ResultScreen.transform, "성공!", 82, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.58f), new Vector2(0.8f, 0.78f), Lime);
            view.ResultSummary = CreateText("ResultSummary", view.ResultScreen.transform, "멀티태스킹 완료", 27, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.45f), new Vector2(0.8f, 0.58f), Muted);
            view.FinalCodePanel = CreatePanel("FinalCodeReveal", view.ResultScreen.transform,
                new Vector2(0.25f, 0.39f), new Vector2(0.75f, 0.57f), Hex(0x151D34F7), CardCornerRadius);
            CreateText("FinalCodeLabel", view.FinalCodePanel.transform, "FINAL ACCESS CODE", 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.70f), new Vector2(0.92f, 0.94f), Orange);
            view.FinalCodeText = CreateText("FinalCode", view.FinalCodePanel.transform, "1  2  0  3", 58, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.73f), Lime);
            CreateText("FinalCodeHelp", view.FinalCodePanel.transform, "난이도 선택에서 FINAL을 누른 뒤 입력하세요", 18, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.24f), Muted);
            view.FinalCodePanel.SetActive(false);
            view.RetryButton = CreateButton("Retry", view.ResultScreen.transform, "다시 도전", 30,
                new Vector2(phase2Mode ? 0.22f : 0.31f, 0.27f), new Vector2(phase2Mode ? 0.39f : 0.49f, 0.38f), Cyan);
            view.NewCombinationButton = CreateButton("NewCombination", view.ResultScreen.transform, "새 조합", 30,
                new Vector2(0.415f, 0.27f), new Vector2(0.585f, 0.38f), Magenta);
            view.NewCombinationButton.gameObject.SetActive(phase2Mode);
            view.ResultMenuButton = CreateButton("ResultMenu", view.ResultScreen.transform, "메인 메뉴", 30,
                new Vector2(phase2Mode ? 0.61f : 0.51f, 0.27f), new Vector2(phase2Mode ? 0.78f : 0.69f, 0.38f), PanelLight);

            view.CatalogScreen = CreateScreen("CatalogScreen", canvas);
            CreateText("CatalogTitle", view.CatalogScreen.transform, "게임 도감", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.84f), new Vector2(0.7f, 0.95f), Color.white);
            view.CatalogBackButton = CreateButton("CatalogBack", view.CatalogScreen.transform, "메인 메뉴", 22,
                new Vector2(0.03f, 0.88f), new Vector2(0.17f, 0.95f), PanelLight);
            string catalogBody = implementedFamilyCount >= 11
                ? "01 / 11  피하기\n\n조작  방향키 또는 W S\n목표  날아오는 물체를 피해 HP를 지키세요\n위험  작은 투사체와 큰 투사체의 속도가 다릅니다"
                : $"구현 완료 | {implementedFamilyCount}/11\n\n피하기 | 클릭 | 칸피하기 | 점프 | 날기 | 칸피하기XY\n\n나머지 게임은 다음 구현 파동에서 추가됩니다";
            view.CatalogDetailText = CreateText("CatalogDetail", view.CatalogScreen.transform, catalogBody,
                31, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0.22f, 0.27f), new Vector2(0.78f, 0.75f), Muted);
            view.CatalogPreviousButton = CreateButton("CatalogPrevious", view.CatalogScreen.transform, "이전", 23,
                new Vector2(0.25f, 0.18f), new Vector2(0.40f, 0.25f), PanelLight);
            view.CatalogNextButton = CreateButton("CatalogNext", view.CatalogScreen.transform, "다음", 23,
                new Vector2(0.60f, 0.18f), new Vector2(0.75f, 0.25f), PanelLight);
            view.CatalogPreviousButton.gameObject.SetActive(phase2Mode);
            view.CatalogNextButton.gameObject.SetActive(phase2Mode);
            CreateText("CatalogBadge", view.CatalogScreen.transform, $"{implementedFamilyCount} / 11 IMPLEMENTED", 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.15f), Cyan);

            view.SettingsScreen = CreateScreen("SettingsScreen", canvas);
            CreateText("SettingsTitle", view.SettingsScreen.transform, "설정", 58, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.80f), new Vector2(0.7f, 0.94f), Color.white);
            view.SettingsBackButton = CreateButton("SettingsBack", view.SettingsScreen.transform, "메인 메뉴", 22,
                new Vector2(0.03f, 0.88f), new Vector2(0.17f, 0.95f), PanelLight);
            view.SettingsSummary = CreateText("SettingsSummary", view.SettingsScreen.transform, "효과음 100%", 28, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.24f, 0.63f), new Vector2(0.76f, 0.78f), Cyan);
            view.VolumeDownButton = CreateButton("VolumeDown", view.SettingsScreen.transform, "효과음 -", 27,
                new Vector2(0.27f, 0.49f), new Vector2(0.47f, 0.59f), PanelLight);
            view.VolumeUpButton = CreateButton("VolumeUp", view.SettingsScreen.transform, "효과음 +", 27,
                new Vector2(0.53f, 0.49f), new Vector2(0.73f, 0.59f), PanelLight);
            view.EffectsToggleButton = CreateButton("EffectsToggle", view.SettingsScreen.transform, "효과음 켜기/끄기", 27,
                new Vector2(0.34f, 0.34f), new Vector2(0.66f, 0.44f), Magenta);
            view.ContrastToggleButton = CreateButton("ContrastToggle", view.SettingsScreen.transform, "고대비 모드", 27,
                new Vector2(0.34f, 0.25f), new Vector2(0.66f, 0.33f), Orange);
            view.FullscreenToggleButton = CreateButton("FullscreenToggle", view.SettingsScreen.transform, "창 / 전체 화면", 25,
                new Vector2(0.27f, 0.14f), new Vector2(0.48f, 0.22f), PanelLight);
            view.ResolutionButton = CreateButton("Resolution", view.SettingsScreen.transform, "해상도 변경", 25,
                new Vector2(0.52f, 0.14f), new Vector2(0.73f, 0.22f), PanelLight);
            CreateText("SettingsHelp", view.SettingsScreen.transform, "설정은 자동 저장됩니다 | ESC로 돌아가기", 19, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.055f), new Vector2(0.75f, 0.105f), Muted);
            view.SettingsScreen.SetActive(false);

            view.UnlockPanel.SetActive(false);
            return view;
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

        private static GameObject CreateScreen(string name, Transform parent)
        {
            return CreatePanel(name, parent, Vector2.zero, Vector2.one, Background);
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
            GameObject root = CreatePanel(name, parent, minimum, maximum, color, ButtonCornerRadius);
            Image image = root.GetComponent<Image>();
            Button button = root.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.2f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.2f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            CreateText("Label", root.transform, label, fontSize, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), color.grayscale > 0.55f ? Background : Color.white);
            return button;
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
    }
}
