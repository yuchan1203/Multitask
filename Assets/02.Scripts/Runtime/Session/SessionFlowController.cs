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
        private readonly MultitaskBootstrap bootstrap;
        private readonly GameAudioService audioService;
        private readonly M3UiView view;
        private readonly GameUiPresenter uiPresenter;
        private readonly SessionHudPresenter hudPresenter;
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

        public bool IsPaused { get; private set; }

        public SessionFlowController(
            MultitaskBootstrap bootstrap,
            GameAudioService audioService,
            M3UiView view,
            GameUiPresenter uiPresenter,
            SessionHudPresenter hudPresenter,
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
            TickTimerWarning();
            if (bootstrap.AppFlow.CurrentState != AppFlowState.StageRunning || bootstrap.Session.Phase != RunPhase.Ready)
            {
                return;
            }

            audioService.PlayMissionSuccess();
            PrepareNextStageIntroduction();
        }

        private void TickTimerWarning()
        {
            RunSession session = bootstrap.Session;
            bool running = bootstrap.AppFlow.CurrentState == AppFlowState.StageRunning
                && session != null
                && session.Phase == RunPhase.StageRunning;
            audioService.TickTimerWarning(running ? session.RemainingTime : float.PositiveInfinity);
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

        public bool CanPause
        {
            get
            {
                AppFlowState state = bootstrap.AppFlow.CurrentState;
                return state == AppFlowState.StageRunning || state == AppFlowState.StageIntroduction;
            }
        }

        public void Pause()
        {
            if (IsPaused || !CanPause)
            {
                return;
            }

            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            SetModulesEnabled(false);
            if (view.PauseOverlay != null)
            {
                view.PauseOverlay.SetActive(true);
                view.PauseOverlay.transform.SetAsLastSibling();
            }
        }

        public void Resume()
        {
            if (!IsPaused)
            {
                return;
            }

            ClearPause();
        }

        public void QuitToMainMenu()
        {
            if (!IsPaused || !CanPause)
            {
                return;
            }

            ClearPause();
            bootstrap.ReturnToMainMenu();
            uiPresenter.ShowOnly(view.MainMenuScreen);
        }

        /// <summary>Restores time, audio and module input. Safe to call when not paused.</summary>
        public void ClearPause()
        {
            bool wasPaused = IsPaused;
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (wasPaused)
            {
                SetModulesEnabled(true);
            }

            view.PauseOverlay?.SetActive(false);
        }

        private void SetModulesEnabled(bool enabled)
        {
            foreach (IMinigameModule module in getModules())
            {
                if (module is Behaviour behaviour && behaviour != null)
                {
                    behaviour.enabled = enabled;
                }
            }
        }

        public void HandleKeyboardShortcuts(
            Action completeIntro,
            Action backFromDifficulty,
            Action closeCatalog,
            Action closeSettings)
        {
            AppFlowState state = bootstrap.AppFlow.CurrentState;
            if (IsPaused)
            {
                if (bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
                {
                    Resume();
                }

                return;
            }
            if (CanPause && bootstrap.Input.WasKeyPressedThisFrame(Key.Escape))
            {
                Pause();
                return;
            }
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
            if (IsPaused && current != AppFlowState.StageRunning && current != AppFlowState.StageIntroduction)
            {
                ClearPause();
            }

            if (current != AppFlowState.Success && current != AppFlowState.Failure)
            {
                return;
            }

            bool success = current == AppFlowState.Success;
            RunSession session = bootstrap.Session;
            DifficultyDefinition completedDifficulty = session.Difficulty;
            if (success)
            {
                RecordClear(completedDifficulty);
            }

            float survived = session.SurvivedSeconds;
            bool newBest = accountStore != null && completedDifficulty != null &&
                           accountStore.RecordSurvival(completedDifficulty.SourceId, survived);
            float best = accountStore != null && completedDifficulty != null
                ? accountStore.BestSeconds(completedDifficulty.SourceId)
                : survived;
            view.ResultTitle.text = success ? "성공!" : "다시 도전!";
            view.ResultTitle.color = success ? M3UiFactory.ResultSuccessInk : M3UiFactory.Magenta;
            view.ResultSummary.text = success
                ? $"{completedDifficulty.DisplayName} 완료 | 남은 HP {Mathf.CeilToInt(session.Health)}"
                : ResultPresentation.FailureSummary(survived, session.ActiveGameCount, best, newBest);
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
