using UnityEngine;

namespace Multitask.UI
{
    internal static class SessionScreenLayout
    {
        public const float HeaderMinY = 0.94f;
        public static readonly Vector2 GridMin = new(0.018f, 0.025f);
        public static readonly Vector2 GridMax = new(0.982f, 0.933f);
        public const float SlotGap = 0.016f;

        public static void GetSlotBounds(int index, out Vector2 slotMin, out Vector2 slotMax)
        {
            float halfGap = SlotGap * 0.5f;
            bool rightColumn = index % 2 == 1;
            bool topRow = index < 2;
            slotMin = new Vector2(
                rightColumn ? 0.5f + halfGap : 0f,
                topRow ? 0.5f + halfGap : 0f);
            slotMax = new Vector2(
                rightColumn ? 1f : 0.5f - halfGap,
                topRow ? 1f : 0.5f - halfGap);
        }

        public static void GetSlotScreenBounds(int index, out Vector2 screenMin, out Vector2 screenMax)
        {
            GetSlotBounds(index, out Vector2 slotMin, out Vector2 slotMax);
            Vector2 gridSize = GridMax - GridMin;
            screenMin = GridMin + Vector2.Scale(slotMin, gridSize);
            screenMax = GridMin + Vector2.Scale(slotMax, gridSize);
        }

        public static void GetInstructionOverlayBounds(int index, out Vector2 overlayMin, out Vector2 overlayMax)
        {
            GetSlotScreenBounds(index, out Vector2 screenMin, out Vector2 screenMax);
            Vector2 size = screenMax - screenMin;
            overlayMin = screenMin + new Vector2(size.x * 0.03f, size.y * 0.06f);
            overlayMax = screenMin + new Vector2(size.x * 0.97f, size.y * 0.94f);
        }
    }
}
