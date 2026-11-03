using System;
using Multitask.Cloud;
using Multitask.Core;
using Multitask.Progress;

namespace Multitask.UI
{
    public sealed partial class GameController
    {
        public void OpenSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.MainMenu || IsSceneLoading) return;
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.Settings);
            ShowScreen(UiScreen.Settings, () =>
            {
                settingsPresenter.Reset();
                uiPresenter.RefreshSettingsUi();
                uiPresenter.RefreshActionKeyLabels();
                uiPresenter.SetAccountCodeFeedback(string.Empty);
                uiPresenter.SetActionKeyFeedback(string.Empty);
                RefreshCloudAccountUi();
            });
        }

        public int SettingsPageIndex => settingsPresenter.CurrentIndex;

        public void PreviousSettingsPage() => ChangeSettingsPage(page => page.PreviousPage());

        public void NextSettingsPage() => ChangeSettingsPage(page => page.NextPage());

        public void SelectSettingsPage(int index) => ChangeSettingsPage(page => page.SelectPage(index));

        private void ChangeSettingsPage(Action<SettingsPresenter> change)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings) return;
            int before = settingsPresenter.CurrentIndex;
            change(settingsPresenter);
            if (settingsPresenter.CurrentIndex == before) return;
            // A half-finished key capture must not wait on a page that is no longer shown.
            CancelActionKeyCapture();
            uiPresenter.SetActionKeyFeedback(string.Empty);
            audioService.PlayCatalogPage();
        }

        public void CloseSettings()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings) return;
            CancelActionKeyCapture();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
            ShowScreen(UiScreen.MainMenu);
        }

        public void DecreaseVolume()
        {
            bool changed = settingsService.SetEffectsVolume(settingsService.EffectsVolume - 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void IncreaseVolume()
        {
            bool changed = settingsService.SetEffectsVolume(settingsService.EffectsVolume + 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void ToggleEffects()
        {
            settingsService.ToggleEffects();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void DecreaseMusicVolume()
        {
            bool changed = settingsService.SetMusicVolume(settingsService.MusicVolume - 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void IncreaseMusicVolume()
        {
            bool changed = settingsService.SetMusicVolume(settingsService.MusicVolume + 0.1f);
            uiPresenter.RefreshSettingsUi();
            if (changed) uiPresenter.SaveSettingsChange();
        }

        public void ToggleFullscreen()
        {
            settingsService.ToggleFullscreen();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void CycleResolution()
        {
            settingsService.CycleResolution();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.SaveSettingsChange();
        }

        public void CopyAccountCode()
        {
            if (View.AccountCodeInput == null || accountStore == null)
            {
                return;
            }

            uiPresenter.RefreshSettingsUi();
            string code = View.AccountCodeInput.text;
            if (TrySetClipboard(code))
            {
                uiPresenter.SetAccountCodeFeedback("코드를 복사했습니다");
                return;
            }

            SelectAccountCodeText();
            uiPresenter.SetAccountCodeFeedback("코드를 직접 복사하세요");
        }

        public void PasteAccountCode()
        {
            if (View.AccountCodeInput == null)
            {
                return;
            }

            string clip = TryGetClipboard();
            if (!string.IsNullOrWhiteSpace(clip))
            {
                View.AccountCodeInput.text = clip.Trim();
                uiPresenter.SetAccountCodeFeedback("붙여넣었습니다");
                return;
            }

            View.AccountCodeInput.ActivateInputField();
            uiPresenter.SetAccountCodeFeedback("입력칸에 코드를 붙여넣으세요");
        }

        public void ApplyAccountCode()
        {
            if (View.AccountCodeInput == null || accountStore == null || settingsService == null)
            {
                return;
            }

            if (!AccountCodeCodec.TryDecode(View.AccountCodeInput.text, out PlayerAccountState imported, out AccountCodeError error))
            {
                uiPresenter.SetAccountCodeFeedback(AccountCodeCodec.FeedbackFor(error));
                return;
            }

            accountStore.ReplaceState(imported);
            settingsService.ApplyFrom(imported);
            uiPresenter.SetDifficultyLabels(difficultyDefinitions);
            RebuildModules();
            uiPresenter.RefreshSettingsUi();
            uiPresenter.RefreshActionKeyLabels();
            uiPresenter.SetAccountCodeFeedback(AccountCodeCodec.FeedbackFor(AccountCodeError.None));
        }

        public void SubmitCloudLogin()
        {
            if (cloudSync == null || View.CloudEmailInput == null)
            {
                return;
            }

            string password = View.CloudPasswordInput != null ? View.CloudPasswordInput.text : string.Empty;
            cloudSync.Login(View.CloudEmailInput.text, password, cloudSync.RememberSession);
            if (View.CloudPasswordInput != null)
            {
                View.CloudPasswordInput.text = string.Empty;
            }
        }

        public void SubmitCloudLogout()
        {
            cloudSync?.Logout();
            RefreshCloudAccountUi();
        }

        public void ToggleCloudRememberSession()
        {
            if (cloudSync == null)
            {
                return;
            }

            cloudSync.SetRememberSession(!cloudSync.RememberSession);
            RefreshCloudAccountUi();
        }

        private void ApplyCloudSettings(PlayerAccountState state)
        {
            if (settingsService == null || state == null)
            {
                return;
            }

            settingsService.ApplyFrom(state);
            uiPresenter?.SetDifficultyLabels(difficultyDefinitions);
            if (IsRunInProgress || !IsGameLoaded)
            {
                // A late cloud response must not tear down the slots of a run in progress.
                modulesNeedRebuild = true;
            }
            else
            {
                RebuildModules();
            }

            uiPresenter?.RefreshSettingsUi();
            uiPresenter?.RefreshActionKeyLabels();
            RefreshCloudAccountUi();
        }

        private void HandleCloudFeedback(string _)
        {
            RefreshCloudAccountUi();
        }

        private void RefreshCloudAccountUi()
        {
            if (uiPresenter == null || cloudSync == null)
            {
                return;
            }

            uiPresenter.SetCloudAccount(
                CloudUserMessages.Status(cloudSync.HasSession, cloudSync.SignedInEmail, cloudSync.LastSyncLabel),
                cloudSync.LastFeedback);
            uiPresenter.SetCloudRememberSession(cloudSync.RememberSession);
        }
    }
}
