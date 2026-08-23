using System;

namespace Multitask.Feedback
{
    /// <summary>
    /// UI-agnostic hook so minigame damage can trigger slot feedback without depending on HUD types.
    /// </summary>
    public static class SlotDamageFlashBridge
    {
        private static Action<int> flashSlot;

        public static void Register(Action<int> handler)
        {
            flashSlot = handler;
        }

        public static void Clear()
        {
            flashSlot = null;
        }

        public static void Notify(int slotIndex)
        {
            flashSlot?.Invoke(slotIndex);
        }
    }
}
