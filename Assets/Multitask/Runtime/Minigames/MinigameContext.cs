using Multitask.Compatibility;
using Multitask.Data;
using Multitask.Events;
using Multitask.Input;

namespace Multitask.Minigames
{
    public sealed class MinigameContext
    {
        public MinigameContext(
            int slotIndex,
            DifficultyDefinition difficulty,
            InputRouter input,
            GameEventBus events,
            ScratchCoordinateAdapter coordinates)
        {
            SlotIndex = slotIndex;
            Difficulty = difficulty;
            Input = input;
            Events = events;
            Coordinates = coordinates;
        }

        public int SlotIndex { get; }
        public DifficultyDefinition Difficulty { get; }
        public InputRouter Input { get; }
        public GameEventBus Events { get; }
        public ScratchCoordinateAdapter Coordinates { get; }
    }
}
