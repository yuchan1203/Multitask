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

        public GameUiPresenter(UiView view, GameSettingsService settingsService, PlayerAccountStore accountStore = null)
        {
            this.view = view;
            this.settingsService = settingsService;
            this.accountStore = accountStore;
        }

        /// <summary>Wires the buttons of a freshly loaded UI half (menu or game); buttons of the other half are empty.</summary>
        public void BindUi(GameController host, UiView half)
        {
            Bind(half.StartButton, host.OpenDifficultySelect);
            Bind(half.CatalogButton, host.OpenCatalog);
            Bind(half.SettingsButton, host.OpenSettings);
            Bind(half.DifficultyBackButton, host.BackFromDifficulty);
            if (half.DifficultyButtons != null)
            {
                for (int index = 0; index < half.DifficultyButtons.Length; index++)
                {
                    int capturedIndex = index;
                    Bind(half.DifficultyButtons[index], () => host.SelectDifficulty(capturedIndex));
                }
            }
            Bind(half.RetryButton, host.Retry);
            Bind(half.NewCombinationButton, host.NewCombination);
            Bind(half.ResultMenuButton, host.ReturnToMainMenu);
            Bind(half.CatalogBackButton, host.CloseCatalog);
            if (half.CatalogRows != null)
            {
                for (int index = 0; index < half.CatalogRows.Length; index++)
                {
                    int capturedIndex = index;
                    Bind(half.CatalogRows[index], () => host.SelectCatalogPage(capturedIndex));
                }
            }

            if (half.SettingsRows != null)
            {
                for (int index = 0; index < half.SettingsRows.Length; index++)
                {
                    int capturedIndex = index;
                    Bind(half.SettingsRows[index], () => host.SelectSettingsPage(capturedIndex));
                }
            }

            Bind(half.SettingsBackButton, host.CloseSettings);
            Bind(half.VolumeDownButton, host.DecreaseVolume);
            Bind(half.VolumeUpButton, host.IncreaseVolume);
            Bind(half.EffectsToggleButton, host.ToggleEffects);
            Bind(half.MusicVolumeDownButton, host.DecreaseMusicVolume);
            Bind(half.MusicVolumeUpButton, host.IncreaseMusicVolume);
            Bind(half.FullscreenToggleButton, host.ToggleFullscreen);
            Bind(half.ResolutionButton, host.CycleResolution);
            Bind(half.AccountCodeCopyButton, host.CopyAccountCode);
            Bind(half.AccountCodePasteButton, host.PasteAccountCode);
            Bind(half.AccountCodeApplyButton, host.ApplyAccountCode);
            Bind(half.CloudLoginButton, host.SubmitCloudLogin);
            Bind(half.CloudLogoutButton, host.SubmitCloudLogout);
            Bind(half.CloudRememberSessionButton, host.ToggleCloudRememberSession);
            Bind(half.ActionRightShiftButton, host.BeginBindRightShiftAction);
            Bind(half.ActionSpaceButton, host.BeginBindSpaceAction);
            Bind(half.PauseResumeButton, host.ResumeRun);
            Bind(half.PauseMenuButton, host.QuitRunToMainMenu);
            Bind(half.CatalogPracticeButton, host.OpenPracticeSetup);
            Bind(half.PracticeSetupBackButton, host.ClosePracticeSetup);
            if (half.PracticeOptionButtons != null)
            {
                for (int index = 0; index < half.PracticeOptionButtons.Length; index++)
                {
                    int capturedIndex = index;
                    Bind(half.PracticeOptionButtons[index], () => host.StartPractice(capturedIndex));
                }
            }
            Bind(half.PracticeQuitButton, host.QuitPractice);
            Bind(half.PracticeRetryButton, host.RestartPractice);
            Bind(half.PracticeResultBackButton, host.QuitPractice);
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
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
            if (view.DifficultyButtons == null || view.DifficultyButtons.Length == 0 || view.DifficultyButtons[0] == null)
            {
                return;
            }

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
            if (view.MusicSummary != null)
            {
                view.MusicSummary.text = RuntimeFontProvider.FormatForDisplay(
                    SettingsLabelPresentation.MusicVolume(settingsService.MusicVolume));
            }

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

        public void SetActionKeyFeedback(string message)
        {
            if (view.ActionKeyFeedback == null)
            {
                return;
            }

            view.ActionKeyFeedback.text = RuntimeFontProvider.FormatForDisplay(message ?? string.Empty);
        }

        public void RefreshActionKeyLabels(bool waitingRightShift = false, bool waitingSpace = false)
        {
            SetButtonLabel(view.ActionRightShiftButton, waitingRightShift
                ? ActionKeyMap.WaitingFeedback
                : $"동작 A | {ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey)}");
            SetButtonLabel(view.ActionSpaceButton, waitingSpace
                ? ActionKeyMap.WaitingFeedback
                : $"동작 B | {ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey)}");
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
    }
}
