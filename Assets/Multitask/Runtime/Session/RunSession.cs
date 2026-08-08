using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Data;
using Multitask.Events;
using UnityEngine;

namespace Multitask.Session
{
    public sealed class RunSession
    {
        public const int RequiredSlotCount = 4;

        private readonly GameEventBus events;
        private readonly List<MinigameSlot> slots = new(RequiredSlotCount);

        public RunSession(GameEventBus eventBus)
        {
            events = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public DifficultyDefinition Difficulty { get; private set; }
        public IReadOnlyList<MinigameSlot> Slots => slots;
        public RunPhase Phase { get; private set; } = RunPhase.Unconfigured;
        public int ActiveTrainingSlot { get; private set; } = -1;
        public float Health { get; private set; }
        public float RemainingTime { get; private set; }

        public void Configure(DifficultyDefinition difficulty, IReadOnlyList<MinigameDefinition> definitions)
        {
            if (difficulty == null)
            {
                throw new ArgumentNullException(nameof(difficulty));
            }
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }
            if (definitions.Count != RequiredSlotCount)
            {
                throw new ArgumentException($"A session requires exactly {RequiredSlotCount} minigames.", nameof(definitions));
            }
            if (definitions.Any(definition => definition == null))
            {
                throw new ArgumentException("A session cannot contain a null minigame definition.", nameof(definitions));
            }
            if (definitions.Select(definition => definition.Id).Distinct(StringComparer.Ordinal).Count() != RequiredSlotCount)
            {
                throw new ArgumentException("A session requires four unique minigame IDs.", nameof(definitions));
            }

            Difficulty = difficulty;
            slots.Clear();
            for (int index = 0; index < definitions.Count; index++)
            {
                slots.Add(new MinigameSlot(index, definitions[index]));
            }

            Health = difficulty.StartingHealth;
            RemainingTime = difficulty.FullRunSeconds;
            ActiveTrainingSlot = -1;
            Phase = RunPhase.Ready;
            events.Publish(new GameEventMessage(GameEventType.SessionConfigured, payload: this));
        }

        public void BeginTrainingSlot(int slotIndex)
        {
            EnsureConfigured();
            if (slotIndex < 0 || slotIndex >= slots.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
            if (Phase != RunPhase.Ready && Phase != RunPhase.Training)
            {
                throw new InvalidOperationException($"Cannot begin training while the session is {Phase}.");
            }

            ActiveTrainingSlot = slotIndex;
            Phase = RunPhase.Training;
            events.Publish(new GameEventMessage(GameEventType.TrainingStarted, slotIndex));
        }

        public void CompleteTrainingSlot(int slotIndex)
        {
            if (Phase != RunPhase.Training || ActiveTrainingSlot != slotIndex)
            {
                throw new InvalidOperationException($"Training slot {slotIndex} is not active.");
            }

            events.Publish(new GameEventMessage(GameEventType.TrainingStopped, slotIndex));
            ActiveTrainingSlot = -1;
        }

        public void BeginFullRun()
        {
            EnsureConfigured();
            if (Phase != RunPhase.Ready && Phase != RunPhase.Training)
            {
                throw new InvalidOperationException($"Cannot begin the full run while the session is {Phase}.");
            }

            ActiveTrainingSlot = -1;
            RemainingTime = Difficulty.FullRunSeconds;
            Phase = RunPhase.Running;
            events.Publish(new GameEventMessage(GameEventType.FullRunStarted, payload: this));
        }

        public void Tick(float deltaTime)
        {
            if (Phase != RunPhase.Running || deltaTime <= 0f)
            {
                return;
            }

            RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
            if (RemainingTime <= 0f)
            {
                Phase = RunPhase.Succeeded;
                events.Publish(new GameEventMessage(GameEventType.SessionSucceeded, payload: this));
            }
        }

        public void ApplyDamage(float amount)
        {
            if ((Phase != RunPhase.Training && Phase != RunPhase.Running) || amount <= 0f)
            {
                return;
            }

            Health = Mathf.Max(0f, Health - amount);
            events.Publish(new GameEventMessage(GameEventType.DamageApplied, value: amount, payload: this));
            if (Health <= 0f)
            {
                Phase = RunPhase.Failed;
                events.Publish(new GameEventMessage(GameEventType.SessionFailed, payload: this));
            }
        }

        public void Stop()
        {
            if (Phase == RunPhase.Unconfigured)
            {
                return;
            }

            ActiveTrainingSlot = -1;
            Phase = RunPhase.Stopped;
            events.Publish(new GameEventMessage(GameEventType.MinigamesStopped, payload: this));
        }

        public void Reset()
        {
            if (Difficulty == null)
            {
                Phase = RunPhase.Unconfigured;
                return;
            }

            Health = Difficulty.StartingHealth;
            RemainingTime = Difficulty.FullRunSeconds;
            ActiveTrainingSlot = -1;
            Phase = RunPhase.Ready;
            events.Publish(new GameEventMessage(GameEventType.SessionReset, payload: this));
        }

        private void EnsureConfigured()
        {
            if (Difficulty == null || slots.Count != RequiredSlotCount || Phase == RunPhase.Unconfigured)
            {
                throw new InvalidOperationException("The run session has not been configured.");
            }
        }
    }
}
