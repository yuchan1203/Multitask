using System;
using Multitask.Compatibility;
using Multitask.Data;
using Multitask.Events;
using Multitask.Feedback;
using Multitask.Input;
using Multitask.Pooling;

namespace Multitask.Minigames
{
    public sealed class MinigameContext
    {
        public MinigameContext(
            int slotIndex,
            DifficultyDefinition difficulty,
            InputRouter input,
            GameEventBus events,
            ScratchCoordinateAdapter coordinates,
            PoolService pool,
            Action<float> applyDamage,
            Action<float> applyHeal = null)
        {
            SlotIndex = slotIndex;
            Difficulty = difficulty;
            Input = input;
            Events = events;
            Coordinates = coordinates;
            Pool = pool;
            this.applyDamage = applyDamage ?? throw new ArgumentNullException(nameof(applyDamage));
            this.applyHeal = applyHeal;
        }

        private readonly Action<float> applyDamage;
        private readonly Action<float> applyHeal;

        public int SlotIndex { get; }
        public DifficultyDefinition Difficulty { get; }
        public InputRouter Input { get; }
        public GameEventBus Events { get; }
        public ScratchCoordinateAdapter Coordinates { get; }
        public PoolService Pool { get; }

        /// <summary>Gives shared health back. Does nothing where healing is not wired (tests, catalog videos).</summary>
        public void ApplyHeal(float amount)
        {
            applyHeal?.Invoke(amount);
        }

        public void ApplyDamage(float amount)
        {
            applyDamage(amount);
            SlotDamageFlashBridge.Notify(SlotIndex);
        }
    }
}
