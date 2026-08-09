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
        public Button IntroContinueButton { get; internal set; }
        public Button StartButton { get; internal set; }
        public Button CatalogButton { get; internal set; }
        public Button DifficultyBackButton { get; internal set; }
        public Button[] DifficultyButtons { get; internal set; }
        public GameObject UnlockPanel { get; internal set; }
        public InputField UnlockInput { get; internal set; }
        public Text UnlockFeedback { get; internal set; }
        public Button UnlockSubmitButton { get; internal set; }
        public Button UnlockCancelButton { get; internal set; }
        public Image HealthFill { get; internal set; }
        public Text HealthText { get; internal set; }
        public Text TimerText { get; internal set; }
        public Text PhaseText { get; internal set; }
        public Text InstructionText { get; internal set; }
        public GameObject InstructionOverlay { get; internal set; }
        public Button SkipTrainingButton { get; internal set; }
        public RectTransform[] SlotAreas { get; internal set; }
        public Text[] SlotTitles { get; internal set; }
        public Text ResultTitle { get; internal set; }
        public Text ResultSummary { get; internal set; }
        public Button RetryButton { get; internal set; }
        public Button ResultMenuButton { get; internal set; }
        public Button CatalogBackButton { get; internal set; }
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

        private static Font font;

        public static M3UiView Create(Transform owner, string milestoneLabel = "M3 VERTICAL SLICE", int implementedFamilyCount = 2)
        {
            var view = new M3UiView();
            RectTransform canvas = CreateCanvas(owner);
            view.Root = canvas.gameObject;
            EnsureEventSystem(owner);

            view.IntroScreen = CreateScreen("IntroScreen", canvas);
            CreateText("Logo", view.IntroScreen.transform, "MULTI\nTASK", 132, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.43f), new Vector2(0.8f, 0.78f), Cyan);
            CreateText("Subtitle", view.IntroScreen.transform, $"CLASSIC REMAKE  ·  {milestoneLabel}", 30, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.35f), new Vector2(0.8f, 0.44f), Muted);
            view.IntroContinueButton = CreateButton("IntroContinue", view.IntroScreen.transform, "아무 키나 눌러 시작", 30,
                new Vector2(0.34f, 0.18f), new Vector2(0.66f, 0.28f), Magenta);

            view.MainMenuScreen = CreateScreen("MainMenuScreen", canvas);
            CreateText("MenuTitle", view.MainMenuScreen.transform, "MULTI TASK", 76, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.7f), new Vector2(0.8f, 0.88f), Cyan);
            CreateText("MenuSubtitle", view.MainMenuScreen.transform, "네 개의 규칙을 동시에 버텨 보세요", 28, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.61f), new Vector2(0.8f, 0.69f), Muted);
            view.StartButton = CreateButton("StartButton", view.MainMenuScreen.transform, "게임 시작", 38,
                new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.54f), Cyan);
            view.CatalogButton = CreateButton("CatalogButton", view.MainMenuScreen.transform, "게임 도감", 30,
                new Vector2(0.39f, 0.27f), new Vector2(0.61f, 0.37f), PanelLight);
            CreateText("MenuHint", view.MainMenuScreen.transform, "← → / W A S D 이동   ·   SPACE / ENTER 클릭", 24, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.08f), new Vector2(0.82f, 0.16f), Muted);

            view.DifficultyScreen = CreateScreen("DifficultyScreen", canvas);
            CreateText("DifficultyTitle", view.DifficultyScreen.transform, "난이도 선택", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.25f, 0.83f), new Vector2(0.75f, 0.95f), Color.white);
            view.DifficultyBackButton = CreateButton("DifficultyBack", view.DifficultyScreen.transform, "← 뒤로", 24,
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
            view.UnlockPanel = CreatePanel("UnlockPanel", view.DifficultyScreen.transform, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f), Hex(0x0B1020F2));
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
            view.PhaseText = CreateText("Phase", header.transform, "연습 1/4", 27, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.15f), new Vector2(0.24f, 0.85f), Cyan);
            GameObject healthBackground = CreatePanel("HealthBackground", header.transform, new Vector2(0.25f, 0.27f), new Vector2(0.59f, 0.73f), PanelLight);
            view.HealthFill = CreateImage("HealthFill", healthBackground.transform, new Vector2(0.015f, 0.1f), new Vector2(0.985f, 0.9f), Lime);
            view.HealthFill.type = Image.Type.Filled;
            view.HealthFill.fillMethod = Image.FillMethod.Horizontal;
            view.HealthText = CreateText("HealthText", healthBackground.transform, "HP 100 / 100", 20, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Color.white);
            view.TimerText = CreateText("Timer", header.transform, "10.0 s", 32, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.74f, 0.1f), new Vector2(0.97f, 0.9f), Orange);
            view.SkipTrainingButton = CreateButton("SkipTraining", header.transform, "연습 건너뛰기", 20,
                new Vector2(0.60f, 0.22f), new Vector2(0.735f, 0.78f), PanelLight);

            GameObject grid = CreatePanel("GameGrid", view.SessionScreen.transform, new Vector2(0.018f, 0.025f), new Vector2(0.982f, 0.865f), Background);
            view.SlotAreas = new RectTransform[4];
            view.SlotTitles = new Text[4];
            Vector2[] slotMin = { new(0f, 0.515f), new(0.507f, 0.515f), new(0f, 0f), new(0.507f, 0f) };
            Vector2[] slotMax = { new(0.493f, 1f), new(1f, 1f), new(0.493f, 0.485f), new(1f, 0.485f) };
            Color[] slotColors = { Hex(0x17243CFF), Hex(0x2A1834FF), Hex(0x193128FF), Hex(0x382A18FF) };
            for (int index = 0; index < 4; index++)
            {
                GameObject slot = CreatePanel($"Slot{index + 1}", grid.transform, slotMin[index], slotMax[index], slotColors[index]);
                view.SlotTitles[index] = CreateText("Title", slot.transform, $"SLOT {index + 1}", 23, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0.035f, 0.87f), new Vector2(0.965f, 0.98f), Color.white);
                view.SlotAreas[index] = CreateRect("PlayArea", slot.transform, new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.855f));
            }
            view.InstructionOverlay = CreatePanel("InstructionOverlay", view.SessionScreen.transform, new Vector2(0.25f, 0.37f), new Vector2(0.75f, 0.64f), Hex(0x080C17F0));
            view.InstructionText = CreateText("Instruction", view.InstructionOverlay.transform, "연습 준비", 31, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), Color.white);

            view.ResultScreen = CreateScreen("ResultScreen", canvas);
            view.ResultTitle = CreateText("ResultTitle", view.ResultScreen.transform, "성공!", 82, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.58f), new Vector2(0.8f, 0.78f), Lime);
            view.ResultSummary = CreateText("ResultSummary", view.ResultScreen.transform, "멀티태스킹 완료", 27, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.2f, 0.45f), new Vector2(0.8f, 0.58f), Muted);
            view.RetryButton = CreateButton("Retry", view.ResultScreen.transform, "다시 도전", 30,
                new Vector2(0.31f, 0.27f), new Vector2(0.49f, 0.38f), Cyan);
            view.ResultMenuButton = CreateButton("ResultMenu", view.ResultScreen.transform, "메인 메뉴", 30,
                new Vector2(0.51f, 0.27f), new Vector2(0.69f, 0.38f), PanelLight);

            view.CatalogScreen = CreateScreen("CatalogScreen", canvas);
            CreateText("CatalogTitle", view.CatalogScreen.transform, "게임 도감", 54, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.3f, 0.84f), new Vector2(0.7f, 0.95f), Color.white);
            view.CatalogBackButton = CreateButton("CatalogBack", view.CatalogScreen.transform, "← 메인 메뉴", 22,
                new Vector2(0.03f, 0.88f), new Vector2(0.17f, 0.95f), PanelLight);
            CreateText("CatalogList", view.CatalogScreen.transform,
                $"구현 완료 · {implementedFamilyCount}/11\n\n01  피하기       ← → / W S\n02  클릭         SPACE / ENTER\n05  칸피하기     A D\n07  점프         ENTER\n09  날기         SPACE\n11  칸피하기XY   방향키\n\n다음 구현 파동\n03  쏘기   04  받기   06  균형   08  양궁   10  들어가기",
                28, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0.19f, 0.18f), new Vector2(0.81f, 0.78f), Muted);
            CreateText("CatalogBadge", view.CatalogScreen.transform, $"{implementedFamilyCount} / 11 IMPLEMENTED", 22, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0.08f), new Vector2(0.62f, 0.15f), Cyan);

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

        public static Text CreateRuntimeText(string name, Transform parent, string value, int fontSize, Vector2 minimum, Vector2 maximum, Color color)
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

        private static GameObject CreatePanel(string name, Transform parent, Vector2 minimum, Vector2 maximum, Color color)
        {
            RectTransform rect = CreateRect(name, parent, minimum, maximum);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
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

        private static Text CreateText(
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
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, fontSize / 2);
            text.resizeTextMaxSize = fontSize;
            text.supportRichText = true;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, int fontSize, Vector2 minimum, Vector2 maximum, Color color)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, color);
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

        private static InputField CreateInputField(string name, Transform parent, Vector2 minimum, Vector2 maximum)
        {
            GameObject root = CreatePanel(name, parent, minimum, maximum, PanelLight);
            InputField input = root.AddComponent<InputField>();
            Text text = CreateText("Text", root.transform, string.Empty, 28, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Color.white);
            Text placeholder = CreateText("Placeholder", root.transform, "4자리 코드", 24, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f), Muted);
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 4;
            input.contentType = InputField.ContentType.IntegerNumber;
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

        private static Font GetFont()
        {
            if (font != null)
            {
                return font;
            }

            font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Arial" }, 32);
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }

        private static Color Hex(uint rgba)
        {
            return new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }
    }
}
