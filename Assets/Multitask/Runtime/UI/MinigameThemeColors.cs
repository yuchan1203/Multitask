using Multitask.Data;
using UnityEngine;

namespace Multitask.UI
{
    /// <summary>
    /// Idle slot/play-area fills. Damage flash keeps a reserved bright red overlay
    /// (hue ~0°); these fills stay on other hues so a hit never looks like the theme.
    /// Colors come from <see cref="MinigameThemePalette"/> when bound, else the built-in defaults.
    /// </summary>
    public static class MinigameThemeColors
    {
        private static MinigameThemePalette palette;

        public static void Bind(MinigameThemePalette value)
        {
            palette = value;
        }

        public static Color SlotBackground(MinigameModuleKind kind)
        {
            return palette != null ? palette.ColorFor(kind) : Fallback(kind);
        }

        public static void ToHsv(Color color, out float hueDegrees, out float saturation, out float value)
        {
            Color.RGBToHSV(color, out float hue, out saturation, out value);
            hueDegrees = hue * 360f;
        }

        private static Color Fallback(MinigameModuleKind kind)
        {
            return kind switch
            {
                MinigameModuleKind.Dodge => Hex(0x1C4D9CFF),
                MinigameModuleKind.ClickGauge => Hex(0x156B8CFF),
                MinigameModuleKind.LaneDodge => Hex(0x8C2766FF),
                MinigameModuleKind.GridDodge => Hex(0x6B2B87FF),
                MinigameModuleKind.Flight => Hex(0x352987FF),
                MinigameModuleKind.Jump => Hex(0x636642FF),
                MinigameModuleKind.Shoot => Hex(0x8F7A1CFF),
                MinigameModuleKind.Catch => Hex(0x197A38FF),
                MinigameModuleKind.Archery => Hex(0xB8631CFF),
                MinigameModuleKind.Balance => Hex(0x216B59FF),
                MinigameModuleKind.EnterTarget => Hex(0x457A22FF),
                _ => Hex(0x17243CFF)
            };
        }

        private static Color Hex(uint value)
        {
            return new Color(
                ((value >> 24) & 0xFF) / 255f,
                ((value >> 16) & 0xFF) / 255f,
                ((value >> 8) & 0xFF) / 255f,
                (value & 0xFF) / 255f);
        }
    }
}
