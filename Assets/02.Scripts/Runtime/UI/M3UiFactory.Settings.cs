using Multitask.Cloud;
using Multitask.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    internal static partial class M3UiFactory
    {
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
