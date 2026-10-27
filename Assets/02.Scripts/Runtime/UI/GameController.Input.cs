using System;
using Multitask.Core;
using Multitask.Progress;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.UI
{
    public sealed partial class GameController
    {
        public void BeginBindRightShiftAction() => BeginActionKeyCapture(rightShiftSlot: true);

        public void BeginBindSpaceAction() => BeginActionKeyCapture(rightShiftSlot: false);

        private void BeginActionKeyCapture(bool rightShiftSlot)
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                return;
            }

            if (View.AccountCodeInput != null) View.AccountCodeInput.DeactivateInputField();
            actionBindSlot = rightShiftSlot ? 1 : 2;
            uiPresenter.RefreshActionKeyLabels(waitingRightShift: rightShiftSlot, waitingSpace: !rightShiftSlot);
            uiPresenter.SetAccountCodeFeedback(ActionKeyMap.WaitingFeedback);
        }

        private void CancelActionKeyCapture()
        {
            if (actionBindSlot == 0)
            {
                return;
            }

            actionBindSlot = 0;
            uiPresenter.RefreshActionKeyLabels();
        }

        private bool PollActionKeyCapture()
        {
            if (actionBindSlot == 0 || bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                return false;
            }

            if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                CancelActionKeyCapture();
                uiPresenter.SetAccountCodeFeedback(string.Empty);
                return true;
            }

            if (!bootstrap.Input.TryGetPressedKeyThisFrame(out Key key))
            {
                return true;
            }

            bool rightShiftSlot = actionBindSlot == 1;
            if (accountStore.TryBindAction(rightShiftSlot, key, out string error))
            {
                actionBindSlot = 0;
                RebuildModules();
                uiPresenter.RefreshSettingsUi();
                uiPresenter.RefreshActionKeyLabels();
                uiPresenter.SetAccountCodeFeedback("동작 키를 저장했습니다");
                return true;
            }

            audioService.PlayBindFail();
            uiPresenter.RefreshActionKeyLabels(waitingRightShift: rightShiftSlot, waitingSpace: !rightShiftSlot);
            uiPresenter.SetAccountCodeFeedback(error);
            return true;
        }

        private void SelectAccountCodeText()
        {
            if (View.AccountCodeInput == null)
            {
                return;
            }

            View.AccountCodeInput.ActivateInputField();
            View.AccountCodeInput.caretPosition = View.AccountCodeInput.text.Length;
            View.AccountCodeInput.selectionAnchorPosition = 0;
            View.AccountCodeInput.selectionFocusPosition = View.AccountCodeInput.text.Length;
        }

        private static bool TrySetClipboard(string value)
        {
            try
            {
                GUIUtility.systemCopyBuffer = value ?? string.Empty;
                return GUIUtility.systemCopyBuffer == (value ?? string.Empty);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string TryGetClipboard()
        {
            try
            {
                return GUIUtility.systemCopyBuffer ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}
