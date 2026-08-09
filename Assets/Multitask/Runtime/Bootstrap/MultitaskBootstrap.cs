using System;
using System.Collections.Generic;
using Multitask.Compatibility;
using Multitask.Core;
using Multitask.Data;
using Multitask.Events;
using Multitask.Input;
using Multitask.Minigames;
using Multitask.Pooling;
using Multitask.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AppFlowController), typeof(InputRouter), typeof(PoolService))]
    public sealed class MultitaskBootstrap : MonoBehaviour
    {
        [SerializeField] private DifficultyDefinition[] difficultyDefinitions = Array.Empty<DifficultyDefinition>();
        [SerializeField] private MinigameDefinition[] minigameDefinitions = Array.Empty<MinigameDefinition>();

        private readonly List<IMinigameModule> modules = new(RunSession.RequiredSlotCount);
        private readonly List<IDisposable> subscriptions = new();

        public AppFlowController AppFlow { get; private set; }
        public InputRouter Input { get; private set; }
        public PoolService Pool { get; private set; }
        public GameEventBus Events { get; private set; }
        public RunSession Session { get; private set; }
        public ScratchCoordinateAdapter Coordinates { get; private set; }
        public IReadOnlyList<DifficultyDefinition> Difficulties => difficultyDefinitions;
        public IReadOnlyList<MinigameDefinition> Minigames => minigameDefinitions;

        private void Awake()
        {
            AppFlow = GetComponent<AppFlowController>();
            Input = GetComponent<InputRouter>();
            Pool = GetComponent<PoolService>();
            Events = new GameEventBus();
            Session = new RunSession(Events);
            Coordinates = new ScratchCoordinateAdapter();
            subscriptions.Add(Events.Subscribe(GameEventType.SessionSucceeded, HandleSessionSucceeded));
            subscriptions.Add(Events.Subscribe(GameEventType.SessionFailed, HandleSessionFailed));
        }

        private void Update()
        {
            Session?.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            foreach (IDisposable subscription in subscriptions)
            {
                subscription.Dispose();
            }
            subscriptions.Clear();
            Events?.Clear();
        }

        public void ConfigureForAuthoring(
            InputActionAsset inputActions,
            DifficultyDefinition[] difficulties,
            MinigameDefinition[] minigames)
        {
            difficultyDefinitions = difficulties ?? Array.Empty<DifficultyDefinition>();
            minigameDefinitions = minigames ?? Array.Empty<MinigameDefinition>();
            Input ??= GetComponent<InputRouter>();
            Input.Configure(inputActions);
        }

        public void BeginSession(
            DifficultyDefinition difficulty,
            IReadOnlyList<MinigameDefinition> definitions,
            IReadOnlyList<IMinigameModule> selectedModules)
        {
            if (selectedModules == null)
            {
                throw new ArgumentNullException(nameof(selectedModules));
            }
            if (selectedModules.Count != RunSession.RequiredSlotCount)
            {
                throw new ArgumentException($"A session requires {RunSession.RequiredSlotCount} modules.", nameof(selectedModules));
            }

            Session.Configure(difficulty, definitions);
            modules.Clear();
            for (int index = 0; index < selectedModules.Count; index++)
            {
                IMinigameModule module = selectedModules[index] ?? throw new ArgumentException("A selected module cannot be null.", nameof(selectedModules));
                if (module.Definition != definitions[index])
                {
                    throw new ArgumentException($"Module {index} is not bound to its selected definition.", nameof(selectedModules));
                }

                module.Initialize(new MinigameContext(index, difficulty, Input, Events, Coordinates, Pool, Session.ApplyDamage));
                modules.Add(module);
            }

            AppFlow.TransitionOrThrow(AppFlowState.SessionSetup);
        }

        public void StartTrainingSlot(int slotIndex)
        {
            StopAllModules();
            Session.BeginTrainingSlot(slotIndex);
            modules[slotIndex].StartGame();
            AppFlow.TransitionOrThrow(AppFlowState.Training);
        }

        public void CompleteTrainingSlot(int slotIndex)
        {
            modules[slotIndex].StopGame();
            Session.CompleteTrainingSlot(slotIndex);
        }

        public void StartFullRun()
        {
            StopAllModules();
            Session.BeginFullRun();
            foreach (IMinigameModule module in modules)
            {
                module.StartGame();
            }
            AppFlow.TransitionOrThrow(AppFlowState.FullRun);
        }

        public void TickSession(float deltaTime)
        {
            Session.Tick(deltaTime);
        }

        public void ApplyDamage(float amount)
        {
            Session.ApplyDamage(amount);
        }

        public void ResetSession()
        {
            StopAllModules();
            foreach (IMinigameModule module in modules)
            {
                module.ResetGame();
            }
            Session.Reset();
        }

        public void RetrySession()
        {
            ResetSession();
            AppFlow.TransitionOrThrow(AppFlowState.SessionSetup);
        }

        public void ReturnToMainMenu()
        {
            StopAllModules();
            foreach (IMinigameModule module in modules)
            {
                module.ResetGame();
            }
            Session.Stop();
            AppFlow.TransitionOrThrow(AppFlowState.MainMenu);
        }

        private void StopAllModules()
        {
            foreach (IMinigameModule module in modules)
            {
                module.StopGame();
            }
        }

        private void HandleSessionSucceeded(GameEventMessage message)
        {
            StopAllModules();
            AppFlow.TransitionOrThrow(AppFlowState.Success);
        }

        private void HandleSessionFailed(GameEventMessage message)
        {
            StopAllModules();
            AppFlow.TransitionOrThrow(AppFlowState.Failure);
        }
    }
}
