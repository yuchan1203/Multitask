using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Cloud;
using Multitask.Core;
using Multitask.Data;
using Multitask.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.UI
{
    public sealed class GameUiPresenter
    {
        private readonly UiView view;
        private readonly GameSettingsService settingsService;
        private readonly PlayerAccountStore accountStore;
        private const float HighContrastDarkFillThreshold = 0.55f;

        private readonly Dictionary<Graphic, Color> baseGraphicColors = new();

        public GameUiPresenter(UiView view, GameSettingsService settingsService, PlayerAccountStore accountStore = null)
        {
            this.view = view;
            this.settingsService = settingsService;
            this.accountStore = accountStore;
        }

        public void BindUi(GameController host, GameAudioService audioService)
        {
            view.IntroContinueButton.onClick.AddListener(host.CompleteIntro);
            view.StartButton.onClick.AddListener(host.OpenDifficultySelect);
            view.CatalogButton.onClick.AddListener(host.OpenCatalog);
            view.SettingsButton?.onClick.AddListener(host.OpenSettings);
            view.DifficultyBackButton.onClick.AddListener(host.BackFromDifficulty);
            for (int index = 0; index < view.DifficultyButtons.Length; index++)
            {
                int capturedIndex = index;
                view.DifficultyButtons[index].onClick.AddListener(() => host.SelectDifficulty(capturedIndex));
            }
            view.RetryButton.onClick.AddListener(host.Retry);
            view.NewCombinationButton?.onClick.AddListener(host.NewCombination);
            view.ResultMenuButton.onClick.AddListener(host.ReturnToMainMenu);
            view.CatalogBackButton.onClick.AddListener(host.CloseCatalog);
            view.CatalogPreviousButton?.onClick.AddListener(host.PreviousCatalogPage);
            view.CatalogNextButton?.onClick.AddListener(host.NextCatalogPage);
            view.SettingsBackButton?.onClick.AddListener(host.CloseSettings);
            view.VolumeDownButton?.onClick.AddListener(host.DecreaseVolume);
            view.VolumeUpButton?.onClick.AddListener(host.IncreaseVolume);
            view.EffectsToggleButton?.onClick.AddListener(host.ToggleEffects);
            view.ContrastToggleButton?.onClick.AddListener(host.ToggleHighContrast);
            view.FullscreenToggleButton?.onClick.AddListener(host.ToggleFullscreen);
            view.ResolutionButton?.onClick.AddListener(host.CycleResolution);
            view.AccountCodeCopyButton?.onClick.AddListener(host.CopyAccountCode);
            view.AccountCodePasteButton?.onClick.AddListener(host.PasteAccountCode);
            view.AccountCodeApplyButton?.onClick.AddListener(host.ApplyAccountCode);
            view.CloudLoginButton?.onClick.AddListener(host.SubmitCloudLogin);
            view.CloudLogoutButton?.onClick.AddListener(host.SubmitCloudLogout);
            view.CloudRememberSessionButton?.onClick.AddListener(host.ToggleCloudRememberSession);
            view.ActionRightShiftButton?.onClick.AddListener(host.BeginBindRightShiftAction);
            view.ActionSpaceButton?.onClick.AddListener(host.BeginBindSpaceAction);
            view.PauseResumeButton?.onClick.AddListener(host.ResumeRun);
            view.PauseMenuButton?.onClick.AddListener(host.QuitRunToMainMenu);
            view.CatalogPracticeButton?.onClick.AddListener(host.OpenPracticeSetup);
            view.PracticeSetupBackButton?.onClick.AddListener(host.ClosePracticeSetup);
            if (view.PracticeOptionButtons != null)
            {
                for (int index = 0; index < view.PracticeOptionButtons.Length; index++)
                {
                    int capturedIndex = index;
                    view.PracticeOptionButtons[index]?.onClick.AddListener(() => host.StartPractice(capturedIndex));
                }
            }
            view.PracticeQuitButton?.onClick.AddListener(host.QuitPractice);
            view.PracticeRetryButton?.onClick.AddListener(host.RestartPractice);
            view.PracticeResultBackButton?.onClick.AddListener(host.QuitPractice);

            foreach (Button button in view.Root.GetComponentsInChildren<Button>(true))
            {
                button.onClick.AddListener(audioService.PlayButtonClick);
            }

            RefreshActionKeyLabels();
        }

        public void ShowOnly(GameObject activeScreen)
        {
            GameObject[] screens =
            {
                view.IntroScreen,
                view.MainMenuScreen,
                view.DifficultyScreen,
                view.SessionScreen,
                view.ResultScreen,
                view.CatalogScreen,
                view.SettingsScreen,
                view.PracticeScreen
            };
            foreach (GameObject screen in screens)
            {
                if (screen != null) screen.SetActive(screen == activeScreen);
            }
        }

        public void SetDifficultyLabels(IReadOnlyList<DifficultyDefinition> difficulties)
        {
            for (int index = 0; index < view.DifficultyButtons.Length; index++)
            {
                TMP_Text label = view.DifficultyButtons[index].GetComponentInChildren<TMP_Text>();
                if (index >= difficulties.Count || difficulties[index] == null)
                {
                    label.text = "준비 중";
                    view.DifficultyButtons[index].interactable = false;
                    continue;
                }

                DifficultyDefinition difficulty = difficulties[index];
                bool unlocked = accountStore != null
                    ? accountStore.IsUnlocked(difficulty.SourceId)
                    : difficulty.SourceId <= 1;
                if (!unlocked)
                {
                    label.text = RuntimeFontProvider.FormatForDisplay(
                        DifficultyProgressPresentation.FormatLocked(difficulty));
                    view.DifficultyButtons[index].interactable = false;
                    continue;
                }

                int plays = accountStore != null ? accountStore.Plays(difficulty.SourceId) : 0;
                int clears = accountStore != null ? accountStore.Clears(difficulty.SourceId) : 0;
                label.text = RuntimeFontProvider.FormatForDisplay(
                    DifficultyProgressPresentation.FormatUnlocked(difficulty, plays, clears));
                view.DifficultyButtons[index].interactable = true;
            }
        }

        public void RefreshSettingsUi()
        {
            if (settingsService == null) return;

            if (view.SettingsSummary != null)
            {
                view.SettingsSummary.text = RuntimeFontProvider.FormatForDisplay(
                    SettingsLabelPresentation.Volume(settingsService.EffectsVolume));
            }

            SetButtonLabel(view.EffectsToggleButton, SettingsLabelPresentation.Effects(settingsService.EffectsEnabled));
            SetButtonLabel(view.ContrastToggleButton, SettingsLabelPresentation.Contrast(settingsService.HighContrast));
            SetButtonLabel(view.FullscreenToggleButton, SettingsLabelPresentation.Fullscreen(settingsService.Fullscreen));
            SetButtonLabel(view.ResolutionButton, SettingsLabelPresentation.Resolution(settingsService.ResolutionLabel));

            if (accountStore != null)
            {
                settingsService.CopyTo(accountStore.State);
                accountStore.Save(AccountSaveKind.LocalOnly);
            }

            if (view.AccountCodeInput != null && accountStore != null)
            {
                view.AccountCodeInput.text = AccountCodeCodec.Encode(accountStore.State);
            }
        }

        public void SaveSettingsChange()
        {
            if (settingsService == null || accountStore == null)
            {
                return;
            }

            settingsService.CopyTo(accountStore.State);
            accountStore.Save(AccountSaveKind.StampAndUpload);
        }

        public void SetCloudAccount(string status, string feedback)
        {
            if (view.CloudAccountStatus != null)
            {
                view.CloudAccountStatus.text = RuntimeFontProvider.FormatForDisplay(status ?? string.Empty);
            }

            if (view.CloudAccountFeedback != null)
            {
                view.CloudAccountFeedback.text = RuntimeFontProvider.FormatForDisplay(feedback ?? string.Empty);
            }
        }

        public void SetCloudRememberSession(bool enabled)
        {
            SetButtonLabel(view.CloudRememberSessionButton, CloudUserMessages.RememberSession(enabled));
        }

        public void SetAccountCodeFeedback(string message)
        {
            if (view.AccountCodeFeedback == null)
            {
                return;
            }

            view.AccountCodeFeedback.text = RuntimeFontProvider.FormatForDisplay(message ?? string.Empty);
        }

        public void RefreshActionKeyLabels(bool waitingRightShift = false, bool waitingSpace = false)
        {
            SetButtonLabel(view.ActionRightShiftButton, waitingRightShift
                ? ActionKeyMap.WaitingFeedback
                : $"동작 A | {ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)}");
            SetButtonLabel(view.ActionSpaceButton, waitingSpace
                ? ActionKeyMap.WaitingFeedback
                : $"동작 B | {ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)}");
            SetButtonLabel(view.IntroContinueButton,
                $"W/A/S/D | 방향키 | {ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)} | {ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)}로 시작");
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null)
            {
                return;
            }

            TMP_Text text = button.GetComponentInChildren<TMP_Text>();
            if (text != null)
            {
                text.text = RuntimeFontProvider.FormatForDisplay(label);
            }
        }

        public void RefreshCombinationUi(IEnumerable<MinigameDefinition> activeDefinitions, bool randomizedSession)
        {
            if (view.CombinationText != null)
            {
                view.CombinationText.text = RuntimeFontProvider.FormatForDisplay(
                    randomizedSession ? "이번 판 조합은 플레이 중 공개됩니다" : string.Empty);
            }
        }

        public void CaptureAndApplyVisualSettings()
        {
            if (view?.Root == null || settingsService == null) return;
            PruneDestroyedGraphics();
            Graphic[] graphics = view.Root.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic graphic in graphics)
            {
                if (ShouldSkipVisualSettings(graphic))
                {
                    continue;
                }

                if (!baseGraphicColors.ContainsKey(graphic)) baseGraphicColors[graphic] = graphic.color;
                Color original = baseGraphicColors[graphic];
                if (!settingsService.HighContrast)
                {
                    graphic.color = original;
                    continue;
                }

                graphic.color = HighContrastColor(original, graphic is TMP_Text);
            }
        }

        public static Color HighContrastColor(Color original, bool isText)
        {
            if (isText)
            {
                return Color.Lerp(original, Color.white, 0.25f);
            }

            if (original.grayscale < 0.25f)
            {
                return new Color(0f, 0f, 0f, original.a);
            }

            // Fills dark enough to carry white text (same threshold as the menu text-colour rule)
            // get darker, so the navy accent stays distinct instead of brightening into the default fill.
            if (original.grayscale <= HighContrastDarkFillThreshold)
            {
                return new Color(original.r * 0.6f, original.g * 0.6f, original.b * 0.6f, original.a);
            }

            float maximum = Mathf.Max(original.r, Mathf.Max(original.g, original.b));
            float scale = maximum <= 0.001f ? 1f : 1f / maximum;
            return new Color(original.r * scale, original.g * scale, original.b * scale, original.a);
        }

        public int TrackedGraphicCount => baseGraphicColors.Count;

        private void PruneDestroyedGraphics()
        {
            List<Graphic> destroyed = null;
            foreach (Graphic graphic in baseGraphicColors.Keys)
            {
                if (graphic != null) continue;
                destroyed ??= new List<Graphic>();
                destroyed.Add(graphic);
            }

            if (destroyed == null) return;
            foreach (Graphic graphic in destroyed) baseGraphicColors.Remove(graphic);
        }

        private bool ShouldSkipVisualSettings(Graphic graphic)
        {
            if (graphic == null)
            {
                return true;
            }

            Transform current = graphic.transform;
            while (current != null)
            {
                if (current.name == "HitFlash" || current.name == "MenuZigzag")
                {
                    return true;
                }

                current = current.parent;
            }

            if (view.SlotPanels != null)
            {
                for (int index = 0; index < view.SlotPanels.Length; index++)
                {
                    if (view.SlotPanels[index] != null && graphic == view.SlotPanels[index])
                    {
                        return true;
                    }
                }
            }

            if (view.SlotAreas == null)
            {
                return false;
            }

            for (int index = 0; index < view.SlotAreas.Length; index++)
            {
                RectTransform area = view.SlotAreas[index];
                if (area != null && (graphic.transform == area || graphic.transform.IsChildOf(area)))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
