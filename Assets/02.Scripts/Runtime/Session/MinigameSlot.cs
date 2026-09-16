using Multitask.Data;

namespace Multitask.Session
{
    public sealed class MinigameSlot
    {
        public MinigameSlot(int index, MinigameDefinition definition)
        {
            Index = index;
            Definition = definition;
        }

        public int Index { get; }
        public MinigameDefinition Definition { get; }
    }
}
