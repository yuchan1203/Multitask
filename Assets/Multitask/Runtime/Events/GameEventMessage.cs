namespace Multitask.Events
{
    public readonly struct GameEventMessage
    {
        public GameEventMessage(GameEventType type, int slotIndex = -1, float value = 0f, object payload = null)
        {
            Type = type;
            SlotIndex = slotIndex;
            Value = value;
            Payload = payload;
        }

        public GameEventType Type { get; }

        public int SlotIndex { get; }

        public float Value { get; }

        public object Payload { get; }
    }
}
