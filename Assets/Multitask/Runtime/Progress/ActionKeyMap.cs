using System;
using UnityEngine.InputSystem;

namespace Multitask.Progress
{
    public static class ActionKeyMap
    {
        public const string RejectedFeedback = "그 키는 쓸 수 없습니다";
        public const string WaitingFeedback = "키를 누르세요";

        public static Key RightShiftKey { get; private set; } = Key.RightShift;
        public static Key SpaceKey { get; private set; } = Key.Space;

        public static void ResetToDefaults()
        {
            RightShiftKey = Key.RightShift;
            SpaceKey = Key.Space;
        }

        public static void Apply(PlayerAccountState state)
        {
            if (state == null)
            {
                ResetToDefaults();
                return;
            }

            Key right = ParseOrDefault(state.actionRightShift, Key.RightShift);
            Key space = ParseOrDefault(state.actionSpace, Key.Space);
            if (right == space || !AccountCodeCodec.IsAllowedActionKey(CanonicalName(right)) ||
                !AccountCodeCodec.IsAllowedActionKey(CanonicalName(space)))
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
            if (state == null || !AccountCodeCodec.IsAllowedActionKey(CanonicalName(key)))
            {
                return false;
            }

            Key other = ParseOrDefault(rightShiftSlot ? state.actionSpace : state.actionRightShift,
                rightShiftSlot ? Key.Space : Key.RightShift);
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

        public static string DisplayName(Key key)
        {
            return key switch
            {
                Key.RightShift => "RIGHT SHIFT",
                Key.LeftShift => "LEFT SHIFT",
                Key.LeftCtrl => "LEFT CTRL",
                Key.RightCtrl => "RIGHT CTRL",
                Key.Space => "SPACE",
                Key.Enter => "ENTER",
                Key.Tab => "TAB",
                Key.Q => "Q",
                Key.E => "E",
                Key.F => "F",
                _ => key.ToString().ToUpperInvariant()
            };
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
    }
}
