using System;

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
        RightShiftAction = 10
    }

    [Flags]
    public enum InputChannel
    {
        None = 0,
        ArrowHorizontal = 1 << 0,
        ArrowVertical = 1 << 1,
        WasdHorizontal = 1 << 2,
        WasdVertical = 1 << 3,
        RightShift = 1 << 4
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
                MinigameControlScheme.RightShiftAction => "RIGHT SHIFT",
                _ => "-"
            };
        }

        public static UnityEngine.InputSystem.Key StartKey(MinigameControlScheme scheme)
        {
            return scheme switch
            {
                MinigameControlScheme.ArrowHorizontal => UnityEngine.InputSystem.Key.LeftArrow,
                MinigameControlScheme.ArrowVertical => UnityEngine.InputSystem.Key.UpArrow,
                MinigameControlScheme.ArrowTwoAxis => UnityEngine.InputSystem.Key.LeftArrow,
                MinigameControlScheme.WasdHorizontal => UnityEngine.InputSystem.Key.A,
                MinigameControlScheme.WasdVertical => UnityEngine.InputSystem.Key.W,
                MinigameControlScheme.WasdTwoAxis => UnityEngine.InputSystem.Key.A,
                MinigameControlScheme.RightShiftAction => UnityEngine.InputSystem.Key.RightShift,
                _ => UnityEngine.InputSystem.Key.None
            };
        }
    }
}
