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
            Action<float> applyDamage)
        {
            SlotIndex = slotIndex;
            Difficulty = difficulty;
            Input = input;
            Events = events;
            Coordinates = coordinates;
            Pool = pool;
            this.applyDamage = applyDamage ?? throw new ArgumentNullException(nameof(applyDamage));
        }

        private readonly Action<float> applyDamage;

        public int SlotIndex { get; }
        public DifficultyDefinition Difficulty { get; }
        public InputRouter Input { get; }
        public GameEventBus Events { get; }
        public ScratchCoordinateAdapter Coordinates { get; }
        public PoolService Pool { get; }

        public void ApplyDamage(float amount)
        {
            applyDamage(amount);
            SlotDamageFlashBridge.Notify(SlotIndex);
        }
    }
}
