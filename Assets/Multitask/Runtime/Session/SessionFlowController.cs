using System;
using System.Collections.Generic;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Minigames;
using Multitask.Progress;
using Multitask.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.UI
{
    public sealed class SessionFlowController
    {
        private const int VeryHardSourceId = 5;
        private const string DefaultFinalUnlockCode = "1203";

        private readonly MultitaskBootstrap bootstrap;
        private readonly GameAudioService audioService;
        private readonly M3UiView view;
        private readonly GameUiPresenter uiPresenter;
        private readonly SessionHudPresenter hudPresenter;
        private readonly IReadOnlyList<DifficultyDefinition> difficultyDefinitions;
        private readonly Func<IReadOnlyList<MinigameDefinition>> getActiveDefinitions;
        private readonly Func<IReadOnlyList<IMinigameModule>> getModules;
        private readonly Func<int> getCurrentSeed;
        private readonly Func<bool> getRandomizedSession;
        private readonly Func<bool> getUseFixedSeedForTesting;
        private readonly Func<bool> waitingForStageStart;
        private readonly Action prepareCombinationForSessionStart;
        private readonly Action prepareCombinationForRetry;
        private readonly Action prepareCombinationForNewCombination;
        private readonly PlayerAccountStore accountStore;

        public SessionFlowController(
            MultitaskBootstrap bootstrap,
            GameAudioService audioService,
            M3UiView view,
            GameUiPresenter uiPresenter,
            SessionHudPresenter hudPresenter,
            IReadOnlyList<DifficultyDefinition> difficultyDefinitions,
            Func<IReadOnlyList<MinigameDefinition>> getActiveDefinitions,
            Func<IReadOnlyList<IMinigameModule>> getModules,
            Func<int> getCurrentSeed,
            Func<bool> getRandomizedSession,
            Func<bool> getUseFixedSeedForTesting,
            Func<bool> waitingForStageStart,
            Action prepareCombinationForSessionStart,
            Action prepareCombinationForRetry,
            Action prepareCombinationForNewCombination,
            PlayerAccountStore accountStore = null)
        {
            this.bootstrap = bootstrap;
            this.audioService = audioService;
            this.view = view;
            this.uiPresenter = uiPresenter;
            this.hudPresenter = hudPresenter;
            this.difficultyDefinitions = difficultyDefinitions;
            this.getActiveDefinitions = getActiveDefinitions;
            this.getModules = getModules;
            this.getCurrentSeed = getCurrentSeed;
            this.getRandomizedSession = getRandomizedSession;
            this.getUseFixedSeedForTesting = getUseFixedSeedForTesting;
            this.waitingForStageStart = waitingForStageStart;
            this.prepareCombinationForSessionStart = prepareCombinationForSessionStart;
            this.prepareCombinationForRetry = prepareCombinationForRetry;
            this.prepareCombinationForNewCombination = prepareCombinationForNewCombination;
            this.accountStore = accountStore;
        }

        public void BeginSession(DifficultyDefinition difficulty)
        {
            prepareCombinationForSessionStart();
            IReadOnlyList<MinigameDefinition> activeDefinitions = getActiveDefinitions();
            IReadOnlyList<IMinigameModule> modules = getModules();
            if (activeDefinitions.Count != RunSession.RequiredSlotCount || modules.Count != RunSession.RequiredSlotCount)
            {
                throw new InvalidOperationException("The playable scene requires four configured minigame modules.");
            }

            UnityEngine.Random.InitState(getCurrentSeed());
            bootstrap.BeginSession(difficulty, activeDefinitions, modules);
            RecordPlay(difficulty);
            PrepareNextStageIntroduction();
            uiPresenter.ShowOnly(view.SessionScreen);
        }

        public void PrepareNextStageIntroduction()
        {
            bootstrap.BeginStageIntroduction();
            view.InstructionOverlay.SetActive(true);
            hudPresenter.UpdateSlotFocus();
            hudPresenter.UpdateInstruction(getActiveDefinitions());
            hudPresenter.UpdateSlotCovers();
            hudPresenter.UpdateSlotTitles();
            hudPresenter.UpdateHud();
        }

        public void UpdateStageFlow()
        {
            if (bootstrap.AppFlow.CurrentState != AppFlowState.StageRunning || bootstrap.Session.Phase != RunPhase.Ready)
            {
                return;
            }

            audioService.PlayMissionSuccess();
            PrepareNextStageIntroduction();
        }

        public void StartCurrentStage()
        {
            if (!waitingForStageStart() || bootstrap.AppFlow.CurrentState != AppFlowState.StageIntroduction)
            {
                return;
            }

            bootstrap.StartNextStage();
            view.InstructionOverlay.SetActive(false);
            hudPresenter.UpdateSlotFocus();
            hudPresenter.UpdateInstruction(getActiveDefinitions());
            hudPresenter.UpdateSlotCovers();
            hudPresenter.UpdateSlotTitles();
        }

        public void Retry()
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state != AppFlowState.Success && state != AppFlowState.Failure)
            {
                return;
            }

            DifficultyDefinition difficulty = bootstrap.Session.Difficulty;
            prepareCombinationForRetry();
            if (getRandomizedSession() && !getUseFixedSeedForTesting())
            {
                BeginSessionWithoutPreparingCombination(difficulty);
                return;
            }

            UnityEngine.Random.InitState(getCurrentSeed());
            bootstrap.RetrySession();
            RecordPlay(difficulty);
            PrepareNextStageIntroduction();
            uiPresenter.ShowOnly(view.SessionScreen);
        }

        public void NewCombination()
        {
            if (!getRandomizedSession() ||
                (bootstrap.AppFlow.CurrentState != AppFlowState.Success && bootstrap.AppFlow.CurrentState != AppFlowState.Failure))
            {
                return;
            }

            DifficultyDefinition difficulty = bootstrap.Session.Difficulty;
            bootstrap.ReturnToMainMenu();
            prepareCombinationForNewCombination();
            bootstrap.AppFlow.TransitionOrThrow(AppFlowState.DifficultySelect);
            BeginSessionWithoutPreparingCombination(difficulty);
        }

        public void HandleKeyboardShortcuts(
            Action completeIntro,
            Action backFromDifficulty,
            Action closeCatalog,
            Action closeSettings)
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (state == AppFlowState.Intro && bootstrap.Input.AllowedGameplayKeyWasPressedThisFrame())
            {
                completeIntro();
                return;
            }
            if (state == AppFlowState.DifficultySelect && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                backFromDifficulty();
                return;
            }
            if (state == AppFlowState.Catalog && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                closeCatalog();
                return;
            }
            if (state == AppFlowState.Settings && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                closeSettings();
                return;
            }
            if (state == AppFlowState.StageIntroduction && waitingForStageStart())
            {
                IReadOnlyList<MinigameDefinition> activeDefinitions = getActiveDefinitions();
                int nextGameIndex = bootstrap.Session.NextGameIndex;
                if (nextGameIndex >= 0 && nextGameIndex < activeDefinitions.Count &&
                    bootstrap.Input.IsAnyKeyHeld(MinigameControlUtility.GameplayKeys(activeDefinitions[nextGameIndex].ControlScheme)))
                {
                    StartCurrentStage();
                }
                return;
            }
            if ((state == AppFlowState.Success || state == AppFlowState.Failure) && bootstrap.Input.WasKeyPressedThisFrame(Key.R))
            {
                Retry();
            }
        }

        public void HandleStateChanged(AppFlowState previous, AppFlowState current)
        {
            if (current != AppFlowState.Success && current != AppFlowState.Failure)
            {
                return;
            }

            bool success = current == AppFlowState.Success;
            DifficultyDefinition completedDifficulty = bootstrap.Session.Difficulty;
            if (success)
            {
                RecordClear(completedDifficulty);
            }
            bool revealFinalCode = success && completedDifficulty != null &&
                completedDifficulty.SourceId == VeryHardSourceId && !completedDifficulty.Hidden;
            view.ResultTitle.text = revealFinalCode ? "VERY HARD CLEAR!" : success ? "성공!" : "다시 도전!";
            view.ResultTitle.color = revealFinalCode ? M3UiFactory.Orange : success ? M3UiFactory.Lime : M3UiFactory.Magenta;
            view.ResultSummary.text = success
                ? $"{completedDifficulty.DisplayName} 완료 | 남은 HP {Mathf.CeilToInt(bootstrap.Session.Health)}"
                : "한 가지씩 보지 말고 화면 전체의 리듬을 읽어 보세요";
            ConfigureFinalCodeReveal(revealFinalCode);
            uiPresenter.ShowOnly(view.ResultScreen);
        }

        private void BeginSessionWithoutPreparingCombination(DifficultyDefinition difficulty)
        {
            IReadOnlyList<MinigameDefinition> activeDefinitions = getActiveDefinitions();
            IReadOnlyList<IMinigameModule> modules = getModules();
            if (activeDefinitions.Count != RunSession.RequiredSlotCount || modules.Count != RunSession.RequiredSlotCount)
            {
                throw new InvalidOperationException("The playable scene requires four configured minigame modules.");
            }

            UnityEngine.Random.InitState(getCurrentSeed());
            bootstrap.BeginSession(difficulty, activeDefinitions, modules);
            RecordPlay(difficulty);
            PrepareNextStageIntroduction();
            uiPresenter.ShowOnly(view.SessionScreen);
        }

        private void ConfigureFinalCodeReveal(bool visible)
        {
            if (view.FinalCodePanel == null)
            {
                return;
            }

            view.ResultSummary.gameObject.SetActive(!visible);
            if (visible && view.FinalCodeText != null)
            {
                DifficultyDefinition hiddenDifficulty = null;
                for (int index = 0; index < difficultyDefinitions.Count; index++)
                {
                    DifficultyDefinition definition = difficultyDefinitions[index];
                    if (definition != null && definition.Hidden)
                    {
                        hiddenDifficulty = definition;
                        break;
                    }
                }
                string unlockCode = string.IsNullOrWhiteSpace(hiddenDifficulty?.LegacyUnlockCode)
                    ? DefaultFinalUnlockCode
                    : hiddenDifficulty.LegacyUnlockCode.Trim();
                view.FinalCodeText.text = string.Join("  ", unlockCode.ToCharArray());
            }
            view.FinalCodePanel.SetActive(visible);
        }

        private void RecordPlay(DifficultyDefinition difficulty)
        {
            if (accountStore == null || difficulty == null)
            {
                return;
            }

            accountStore.RecordPlay(difficulty.SourceId);
        }

        private void RecordClear(DifficultyDefinition difficulty)
        {
            if (accountStore == null || difficulty == null)
            {
                return;
            }

            accountStore.RecordClear(difficulty.SourceId);
        }
    }
}
