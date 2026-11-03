using UnityEngine;

namespace Multitask.UI
{
    /// <summary>
    /// Toy-block menu theme (GAME_DESIGN_SPEC §17): the main menu's red/yellow/green/blue on paper, ink borders and
    /// ink text. Every menu screen that moved to this theme takes its colours and sizes from here.
    /// Sizes are in 1920x1080 reference units.
    /// </summary>
    public static class MenuTheme
    {
        public static readonly Color Paper = Hex(0xFFF6E5FF);
        public static readonly Color Block = Hex(0xFFFFFFFF);
        public static readonly Color Ink = Hex(0x2B2B2BFF);
        public static readonly Color MutedInk = Hex(0x6B6862FF);
        public static readonly Color Red = Hex(0xFF8A8AFF);
        public static readonly Color Yellow = Hex(0xFFE07AFF);
        public static readonly Color Green = Hex(0x9BE58AFF);
        public static readonly Color Blue = Hex(0x7FC8FFFF);

        /// <summary>Main action, one per screen: yellow, the emphasis colour (red and the other screen colours belong to screens).</summary>
        public static Color PrimaryAction => Yellow;

        public const float Border = 5f;
        public const float PressBorder = 10f;
        public const float BlockRadius = 18f;
        public const float TagRadius = 8f;
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        /// <summary>
        /// Anchors for a rectangle given in reference pixels measured from the top-left corner
        /// (x grows right, top grows down), so layouts can be written the way they are drawn.
        /// </summary>
        public static void TopLeftRect(float left, float top, float right, float bottom, out Vector2 minimum, out Vector2 maximum)
        {
            minimum = new Vector2(left / ReferenceWidth, 1f - bottom / ReferenceHeight);
            maximum = new Vector2(right / ReferenceWidth, 1f - top / ReferenceHeight);
        }

        private static Color Hex(uint rgba)
        {
            return new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
        }
    }
}
