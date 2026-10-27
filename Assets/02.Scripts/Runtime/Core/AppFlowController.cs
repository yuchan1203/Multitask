using System;
using System.Collections.Generic;
using UnityEngine;

namespace Multitask.Core
{
    [DisallowMultipleComponent]
    public sealed class AppFlowController : MonoBehaviour
    {
        private static readonly IReadOnlyDictionary<AppFlowState, HashSet<AppFlowState>> AllowedTransitions =
            new Dictionary<AppFlowState, HashSet<AppFlowState>>
            {
                [AppFlowState.Boot] = new() { AppFlowState.Intro, AppFlowState.MainMenu },
                [AppFlowState.Intro] = new() { AppFlowState.MainMenu },
                [AppFlowState.MainMenu] = new() { AppFlowState.DifficultySelect, AppFlowState.Catalog, AppFlowState.Settings },
                [AppFlowState.DifficultySelect] = new() { AppFlowState.MainMenu, AppFlowState.SessionSetup },
                [AppFlowState.SessionSetup] = new() { AppFlowState.StageIntroduction, AppFlowState.MainMenu },
                [AppFlowState.StageIntroduction] = new() { AppFlowState.StageRunning, AppFlowState.Failure, AppFlowState.MainMenu },
                [AppFlowState.StageRunning] = new() { AppFlowState.StageIntroduction, AppFlowState.Success, AppFlowState.Failure, AppFlowState.MainMenu },
                [AppFlowState.Success] = new() { AppFlowState.MainMenu, AppFlowState.DifficultySelect, AppFlowState.SessionSetup },
                [AppFlowState.Failure] = new() { AppFlowState.MainMenu, AppFlowState.DifficultySelect, AppFlowState.SessionSetup },
                [AppFlowState.Catalog] = new() { AppFlowState.MainMenu, AppFlowState.Practice },
                [AppFlowState.Settings] = new() { AppFlowState.MainMenu },
                [AppFlowState.Practice] = new() { AppFlowState.Catalog, AppFlowState.MainMenu }
            };

        public AppFlowState CurrentState { get; private set; } = AppFlowState.Boot;

        public bool IsInitialized { get; private set; }

        public event Action<AppFlowState, AppFlowState> StateChanged;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize(AppFlowState initialState = AppFlowState.Boot)
        {
            CurrentState = initialState;
            IsInitialized = true;
        }

        public bool CanTransitionTo(AppFlowState nextState)
        {
            return AllowedTransitions.TryGetValue(CurrentState, out HashSet<AppFlowState> allowed) && allowed.Contains(nextState);
        }

        public bool TryTransition(AppFlowState nextState)
        {
            if (!IsInitialized)
            {
                Initialize();
            }

            if (!CanTransitionTo(nextState))
            {
                return false;
            }

            AppFlowState previousState = CurrentState;
            CurrentState = nextState;
            StateChanged?.Invoke(previousState, nextState);
            return true;
        }

        public void TransitionOrThrow(AppFlowState nextState)
        {
            if (!TryTransition(nextState))
            {
                throw new InvalidOperationException($"Invalid app flow transition: {CurrentState} -> {nextState}");
            }
        }
    }
}
