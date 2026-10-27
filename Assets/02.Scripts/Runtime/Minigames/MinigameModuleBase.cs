using System;
using Multitask.Data;
using UnityEngine;

namespace Multitask.Minigames
{
    public abstract class MinigameModuleBase : MonoBehaviour, IMinigameModule
    {
        [SerializeField] private MinigameDefinition definition;

        protected MinigameContext Context { get; private set; }

        public MinigameDefinition Definition => definition;
        public bool IsInitialized { get; private set; }
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Play-mode verifiers and tests often call <see cref="StartGame"/> with a null InputRouter.
        /// Update must skip input polling in that case instead of throwing.
        /// </summary>
        protected bool HasGameplayInput => IsRunning && Context?.Input != null;

        /// <summary>Difficulty curve: multiplies how fast hazards, items and gauges move (1 = original pace).</summary>
        protected float ObjectSpeedScale => Context?.Difficulty != null ? Context.Difficulty.ObjectSpeedMultiplier : 1f;

        /// <summary>Difficulty curve: multiplies the wait between spawns and target cycles (below 1 = more often).</summary>
        protected float SpawnIntervalScale => Context?.Difficulty != null ? Context.Difficulty.SpawnIntervalMultiplier : 1f;

        public void SetDefinition(MinigameDefinition value)
        {
            definition = value;
        }

        public void Initialize(MinigameContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            IsRunning = false;
            IsInitialized = true;
            OnInitialized();
        }

        public void StartGame()
        {
            EnsureInitialized();
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            OnGameStarted();
        }

        public void StopGame()
        {
            if (!IsInitialized || !IsRunning)
            {
                return;
            }

            IsRunning = false;
            OnGameStopped();
        }

        public void ResetGame()
        {
            if (!IsInitialized)
            {
                return;
            }

            StopGame();
            OnGameReset();
        }

        protected virtual void OnInitialized() { }
        protected virtual void OnGameStarted() { }
        protected virtual void OnGameStopped() { }
        protected virtual void OnGameReset() { }

        private void EnsureInitialized()
        {
            if (!IsInitialized)
            {
                throw new InvalidOperationException($"{GetType().Name} must be initialized before it starts.");
            }
        }
    }
}
