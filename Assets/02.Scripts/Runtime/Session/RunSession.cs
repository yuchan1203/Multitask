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
        public const float FirstStageSeconds = 10f;
        public const float SecondStageSeconds = 15f;
        public const float ThirdStageSeconds = 20f;

        private readonly GameEventBus events;
        private readonly List<MinigameSlot> slots = new(RequiredSlotCount);

        public RunSession(GameEventBus eventBus)
        {
            events = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public DifficultyDefinition Difficulty { get; private set; }
        public IReadOnlyList<MinigameSlot> Slots => slots;
        public RunPhase Phase { get; private set; } = RunPhase.Unconfigured;
        public int ActiveGameCount { get; private set; }
        public int NextGameIndex => Mathf.Clamp(ActiveGameCount, 0, RequiredSlotCount - 1);
        public float Health { get; private set; }
        public float RemainingTime { get; private set; }
        public float SurvivedSeconds { get; private set; }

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
            RemainingTime = 0f;
            SurvivedSeconds = 0f;
            ActiveGameCount = 0;
            Phase = RunPhase.Ready;
            events.Publish(new GameEventMessage(GameEventType.SessionConfigured, payload: this));
        }

        public void BeginStageIntroduction()
        {
            EnsureConfigured();
            if (ActiveGameCount >= RequiredSlotCount)
            {
                throw new InvalidOperationException("All four minigames are already active.");
            }
            if (Phase != RunPhase.Ready)
            {
                throw new InvalidOperationException($"Cannot show the next game introduction while the session is {Phase}.");
            }

            Phase = RunPhase.StageIntroduction;
            events.Publish(new GameEventMessage(GameEventType.StageIntroductionStarted, NextGameIndex, payload: this));
        }

        public void StartNextStage()
        {
            if (Phase != RunPhase.StageIntroduction)
            {
                throw new InvalidOperationException($"Cannot start the next stage while the session is {Phase}.");
            }

            ActiveGameCount++;
            RemainingTime = DurationForActiveGameCount(ActiveGameCount);
            Phase = RunPhase.StageRunning;
            events.Publish(new GameEventMessage(GameEventType.StageStarted, ActiveGameCount, payload: this));
        }

        public void Tick(float deltaTime)
        {
            if (Phase != RunPhase.StageRunning || deltaTime <= 0f)
            {
                return;
            }

            SurvivedSeconds += Mathf.Min(deltaTime, RemainingTime);
            RemainingTime = Mathf.Max(0f, RemainingTime - deltaTime);
            if (RemainingTime <= 0f)
            {
                if (ActiveGameCount >= RequiredSlotCount)
                {
                    Phase = RunPhase.Succeeded;
                    events.Publish(new GameEventMessage(GameEventType.SessionSucceeded, payload: this));
                }
                else
                {
                    Phase = RunPhase.Ready;
                    events.Publish(new GameEventMessage(GameEventType.StageCompleted, ActiveGameCount, payload: this));
                }
            }
        }

        public void ApplyDamage(float amount)
        {
            ApplyDamage(amount, -1);
        }

        public void ApplyDamage(float amount, int slotIndex)
        {
            if (Phase != RunPhase.StageRunning || amount <= 0f)
            {
                return;
            }

            Health = Mathf.Max(0f, Health - amount);
            events.Publish(new GameEventMessage(GameEventType.DamageApplied, slotIndex, amount, this));
            if (Health <= 0f)
            {
                Phase = RunPhase.Failed;
                events.Publish(new GameEventMessage(GameEventType.SessionFailed, payload: this));
            }
        }

        /// <summary>Gives health back (a jump-stage coin), never above the difficulty's starting health.</summary>
        public void ApplyHeal(float amount, int slotIndex)
        {
            if (Phase != RunPhase.StageRunning || amount <= 0f || Difficulty == null)
            {
                return;
            }

            float healed = Mathf.Min(Difficulty.StartingHealth, Health + amount);
            if (healed <= Health)
            {
                return;
            }

            Health = healed;
            events.Publish(new GameEventMessage(GameEventType.HealApplied, slotIndex, amount, this));
        }

        public void Stop()
        {
            if (Phase == RunPhase.Unconfigured)
            {
                return;
            }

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
            RemainingTime = 0f;
            SurvivedSeconds = 0f;
            ActiveGameCount = 0;
            Phase = RunPhase.Ready;
            events.Publish(new GameEventMessage(GameEventType.SessionReset, payload: this));
        }

        public float DurationForActiveGameCount(int activeGameCount)
        {
            return activeGameCount switch
            {
                1 => FirstStageSeconds,
                2 => SecondStageSeconds,
                3 => ThirdStageSeconds,
                4 => Difficulty.FullRunSeconds,
                _ => throw new ArgumentOutOfRangeException(nameof(activeGameCount))
            };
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
