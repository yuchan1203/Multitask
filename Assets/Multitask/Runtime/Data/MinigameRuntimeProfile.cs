using System;
using Multitask.Progress;
using UnityEngine.InputSystem;

namespace Multitask.Data
{
    public enum MinigameModuleKind
    {
        Unknown = 0,
        Dodge = 1,
        ClickGauge = 2,
        LaneDodge = 3,
        GridDodge = 4,
        Flight = 5,
        Jump = 6,
        Shoot = 7,
        Catch = 8,
        Archery = 9,
        Balance = 10,
        EnterTarget = 11
    }

    public enum MinigameControlScheme
    {
        None = 0,
        ArrowHorizontal = 1,
        ArrowVertical = 2,
        ArrowTwoAxis = 3,
        WasdHorizontal = 4,
        WasdVertical = 5,
        WasdTwoAxis = 6,
        RightShiftAction = 10,
        SpaceAction = 11
    }

    [Flags]
    public enum InputChannel
    {
        None = 0,
        ArrowHorizontal = 1 << 0,
        ArrowVertical = 1 << 1,
        WasdHorizontal = 1 << 2,
        WasdVertical = 1 << 3,
        RightShift = 1 << 4,
        Space = 1 << 5
    }

    public static class MinigameControlUtility
    {
        public static InputChannel Channels(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.ArrowHorizontal => InputChannel.ArrowHorizontal,
                MinigameControlScheme.ArrowVertical => InputChannel.ArrowVertical,
                MinigameControlScheme.ArrowTwoAxis => InputChannel.ArrowHorizontal | InputChannel.ArrowVertical,
                MinigameControlScheme.WasdHorizontal => InputChannel.WasdHorizontal,
                MinigameControlScheme.WasdVertical => InputChannel.WasdVertical,
                MinigameControlScheme.WasdTwoAxis => InputChannel.WasdHorizontal | InputChannel.WasdVertical,
                MinigameControlScheme.RightShiftAction => InputChannel.RightShift,
                MinigameControlScheme.SpaceAction => InputChannel.Space,
                _ => InputChannel.None
            };
        }

        /// <summary>
        /// True when the control scheme moves the player on the vertical screen axis
        /// and hazards/items travel along the horizontal axis (GAME_DESIGN_SPEC §5).
        /// </summary>
        public static bool UsesVerticalPlayAxis(MinigameControlScheme scheme)
        {
            return scheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical;
        }

        public static string DefaultHint(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.ArrowHorizontal => "LEFT / RIGHT",
                MinigameControlScheme.ArrowVertical => "UP / DOWN",
                MinigameControlScheme.ArrowTwoAxis => "방향키",
                MinigameControlScheme.WasdHorizontal => "A / D",
                MinigameControlScheme.WasdVertical => "W / S",
                MinigameControlScheme.WasdTwoAxis => "W A S D",
                MinigameControlScheme.RightShiftAction => ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey),
                MinigameControlScheme.SpaceAction => ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey),
                _ => "-"
            };
        }

        /// <summary>Canonical display / primary key. Stage start accepts every <see cref="GameplayKeys"/> entry.</summary>
        public static Key StartKey(MinigameControlScheme scheme)
        {
            Key[] keys = GameplayKeys(scheme);
            return keys.Length > 0 ? keys[0] : Key.None;
        }

        public static Key[] GameplayKeys(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.ArrowHorizontal => new[] { Key.LeftArrow, Key.RightArrow },
                MinigameControlScheme.ArrowVertical => new[] { Key.UpArrow, Key.DownArrow },
                MinigameControlScheme.ArrowTwoAxis => new[] { Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow },
                MinigameControlScheme.WasdHorizontal => new[] { Key.A, Key.D },
                MinigameControlScheme.WasdVertical => new[] { Key.W, Key.S },
                MinigameControlScheme.WasdTwoAxis => new[] { Key.W, Key.A, Key.S, Key.D },
                MinigameControlScheme.RightShiftAction => new[] { ActionKeyMap.RightShiftKey },
                MinigameControlScheme.SpaceAction => new[] { ActionKeyMap.SpaceKey },
                _ => Array.Empty<Key>()
            };
        }

        public static string ResolvedDisplayName(MinigameDefinition definition)
        {
            if (definition == null)
            {
                return "-";
            }

            return ResolveActionKeyTokens(definition, definition.DisplayName);
        }

        public static string ResolvedControlHint(MinigameDefinition definition)
        {
            if (definition == null)
            {
                return "-";
            }

            return ResolveActionKeyTokens(definition, definition.ControlHint);
        }

        private static string ResolveActionKeyTokens(MinigameDefinition definition, string text)
        {
            if (definition.ControlScheme is not (MinigameControlScheme.RightShiftAction or MinigameControlScheme.SpaceAction))
            {
                return string.IsNullOrEmpty(text) ? "-" : text;
            }

            return ReplaceActionKeyTokens(text, DefaultHint(definition.ControlScheme));
        }

        private static string ReplaceActionKeyTokens(string hint, string display)
        {
            if (string.IsNullOrEmpty(hint))
            {
                return display;
            }

            string replaced = ReplaceIgnoreCase(hint, "RIGHT SHIFT", display);
            replaced = ReplaceIgnoreCase(replaced, "오른쪽 SHIFT", display);
            replaced = ReplaceIgnoreCase(replaced, "NUMPAD 0", display);
            replaced = ReplaceIgnoreCase(replaced, "SPACE", display);
            return replaced;
        }

        private static string ReplaceIgnoreCase(string value, string token, string replacement)
        {
            int index = 0;
            while (index <= value.Length - token.Length)
            {
                int found = value.IndexOf(token, index, StringComparison.OrdinalIgnoreCase);
                if (found < 0)
                {
                    break;
                }

                value = value.Substring(0, found) + replacement + value.Substring(found + token.Length);
                index = found + replacement.Length;
            }

            return value;
        }
    }
}
