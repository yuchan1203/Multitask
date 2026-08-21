using System;
using TMPro;
using UnityEngine;

namespace Multitask.UI
{
    public static class RuntimeFontProvider
    {
        public const string ResourcePath = "Fonts/BMJUA_ttf SDF 2";

        private static TMP_FontAsset cachedFont;

        public static TMP_FontAsset Font
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.Load<TMP_FontAsset>(ResourcePath);
                    if (cachedFont == null)
                    {
                        Debug.LogError($"[RuntimeFont] Missing bundled TMP font at Resources/{ResourcePath}.");
                    }
                }

                return cachedFont;
            }
        }

        public static bool SupportsText(string value, out uint missingUnicode)
        {
            missingUnicode = 0;
            TMP_FontAsset font = Font;
            if (font == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(value))
            {
                return true;
            }

            for (int index = 0; index < value.Length; index++)
            {
                uint unicode = value[index];
                if (char.IsHighSurrogate(value[index]) && index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    unicode = (uint)char.ConvertToUtf32(value[index], value[index + 1]);
                    index++;
                }

                if (unicode <= char.MaxValue &&
                    (char.IsWhiteSpace((char)unicode) || font.HasCharacter((char)unicode, true, false)))
                {
                    continue;
                }

                missingUnicode = unicode;
                return false;
            }

            return true;
        }

        public static string FormatForDisplay(string value)
        {
            return string.IsNullOrEmpty(value)
                ? value
                : value.Replace("·", "|")
                    .Replace("←", "LEFT")
                    .Replace("→", "RIGHT")
                    .Replace("↑", "UP")
                    .Replace("↓", "DOWN")
                    .Replace("×", "x")
                    .Replace("°", "도");
        }

        public static void ResetCacheForTests()
        {
            cachedFont = null;
        }
    }
}
