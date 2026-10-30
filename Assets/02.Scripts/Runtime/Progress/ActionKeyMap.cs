using System;
using System.Text;
using UnityEngine.InputSystem;

namespace Multitask.Progress
{
    public static class ActionKeyMap
    {
        public const string RejectedFeedback = "그 키는 쓸 수 없습니다";
        public const string WaitingFeedback = "키를 누르세요";

        public const Key DefaultRightHandActionKey = Key.Numpad0;

        public static Key RightShiftKey { get; private set; } = DefaultRightHandActionKey;
        public static Key SpaceKey { get; private set; } = Key.Space;

        public static void ResetToDefaults()
        {
            RightShiftKey = DefaultRightHandActionKey;
            SpaceKey = Key.Space;
        }

        public static void Apply(PlayerAccountState state)
        {
            if (state == null)
            {
                ResetToDefaults();
                return;
            }

            Key right = ParseOrDefault(state.actionRightShift, DefaultRightHandActionKey);
            Key space = ParseOrDefault(state.actionSpace, Key.Space);
            if (right == space || !IsAllowedActionKey(right) || !IsAllowedActionKey(space))
            {
                ResetToDefaults();
                return;
            }

            RightShiftKey = right;
            SpaceKey = space;
        }

        public static bool TryAssign(bool rightShiftSlot, Key key, PlayerAccountState state, out string error)
        {
            error = RejectedFeedback;
            if (state == null || !IsAllowedActionKey(key))
            {
                return false;
            }

            Key other = ParseOrDefault(rightShiftSlot ? state.actionSpace : state.actionRightShift,
                rightShiftSlot ? Key.Space : DefaultRightHandActionKey);
            if (key == other)
            {
                return false;
            }

            if (rightShiftSlot)
            {
                state.actionRightShift = CanonicalName(key);
            }
            else
            {
                state.actionSpace = CanonicalName(key);
            }

            Apply(state);
            error = string.Empty;
            return true;
        }

        public static bool IsAllowedActionKey(string keyName)
        {
            return !string.IsNullOrWhiteSpace(keyName) &&
                   Enum.TryParse(keyName.Trim(), ignoreCase: true, out Key key) &&
                   IsAllowedActionKey(key);
        }

        public static bool IsAllowedActionKey(Key key)
        {
            if (!Enum.IsDefined(typeof(Key), key))
            {
                return false;
            }

            switch (key)
            {
                case Key.None:
#pragma warning disable CS0618 // Obsolete dummy key, but the Input System can still report it; keep it rejected.
                case Key.IMESelected:
#pragma warning restore CS0618
                case Key.W:
                case Key.A:
                case Key.S:
                case Key.D:
                case Key.UpArrow:
                case Key.DownArrow:
                case Key.LeftArrow:
                case Key.RightArrow:
                case Key.Escape:
                    return false;
                default:
                    return true;
            }
        }

        public static string DisplayName(Key key)
        {
            switch (key)
            {
                case Key.Numpad0: return "NUMPAD 0";
                case Key.Digit0: return "0";
                case Key.Digit1: return "1";
                case Key.Digit2: return "2";
                case Key.Digit3: return "3";
                case Key.Digit4: return "4";
                case Key.Digit5: return "5";
                case Key.Digit6: return "6";
                case Key.Digit7: return "7";
                case Key.Digit8: return "8";
                case Key.Digit9: return "9";
                case Key.RightShift: return "RIGHT SHIFT";
                case Key.LeftShift: return "LEFT SHIFT";
                case Key.LeftCtrl: return "LEFT CTRL";
                case Key.RightCtrl: return "RIGHT CTRL";
                case Key.LeftAlt: return "LEFT ALT";
                case Key.RightAlt: return "RIGHT ALT";
                case Key.Space: return "SPACE";
                case Key.Enter: return "ENTER";
                case Key.Tab: return "TAB";
                default:
                    return Humanize(key.ToString());
            }
        }

        public static string CanonicalName(Key key) => key.ToString();

        public static string ActionPairHint()
        {
            return $"{DisplayName(RightShiftKey)} 또는 {DisplayName(SpaceKey)} (배정된 키만)";
        }

        private static Key ParseOrDefault(string name, Key fallback)
        {
            if (string.IsNullOrWhiteSpace(name) || !Enum.TryParse(name.Trim(), ignoreCase: true, out Key key))
            {
                return fallback;
            }

            return key;
        }

        private static string Humanize(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }

            var builder = new StringBuilder(name.Length + 8);
            for (int index = 0; index < name.Length; index++)
            {
                char character = name[index];
                if (index > 0 && (char.IsUpper(character) || char.IsDigit(character)) && !char.IsDigit(name[index - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(char.ToUpperInvariant(character));
            }

            return builder.ToString();
        }
    }
}
