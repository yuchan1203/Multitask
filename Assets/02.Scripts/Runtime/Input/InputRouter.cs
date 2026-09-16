using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Multitask.Progress;

namespace Multitask.Input
{
    [DisallowMultipleComponent]
    public sealed class InputRouter : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        public InputActionAsset Actions => actions;

        private void OnEnable()
        {
            actions?.Enable();
        }

        private void OnDisable()
        {
            actions?.Disable();
        }

        public void Configure(InputActionAsset inputActions)
        {
            bool wasEnabled = isActiveAndEnabled && actions != null;
            if (wasEnabled)
            {
                actions.Disable();
            }

            actions = inputActions;
            if (isActiveAndEnabled)
            {
                actions?.Enable();
            }
        }

        public InputAction FindAction(string actionNameOrId)
        {
            return actions == null || string.IsNullOrWhiteSpace(actionNameOrId)
                ? null
                : actions.FindAction(actionNameOrId, false);
        }

        public bool IsHeld(string actionNameOrId)
        {
            return FindAction(actionNameOrId)?.IsPressed() ?? false;
        }

        public bool WasPressedThisFrame(string actionNameOrId)
        {
            return FindAction(actionNameOrId)?.WasPressedThisFrame() ?? false;
        }

        public Vector2 ReadVector2(string actionNameOrId)
        {
            InputAction action = FindAction(actionNameOrId);
            return action == null ? Vector2.zero : action.ReadValue<Vector2>();
        }

        public bool AllowedGameplayKeyWasPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            Key[] allowedKeys =
            {
                Key.W, Key.A, Key.S, Key.D,
                Key.UpArrow, Key.LeftArrow, Key.DownArrow, Key.RightArrow,
                ActionKeyMap.RightShiftKey, ActionKeyMap.SpaceKey
            };
            foreach (Key key in allowedKeys)
            {
                if (WasKeyPressedThisFrame(key))
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryGetPressedKeyThisFrame(out Key key)
        {
            key = Key.None;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            foreach (KeyControl control in keyboard.allKeys)
            {
                if (control != null && control.wasPressedThisFrame)
                {
                    key = control.keyCode;
                    return key != Key.None;
                }
            }

            return false;
        }

        public bool WasKeyPressedThisFrame(Key key)
        {
            return IsControlPressedThisFrame(ControlFor(key)) ||
                   IsControlPressedThisFrame(AlternateControlFor(key));
        }

        public bool WasKeyReleasedThisFrame(Key key)
        {
            return IsControlReleasedThisFrame(ControlFor(key)) ||
                   IsControlReleasedThisFrame(AlternateControlFor(key));
        }

        public bool IsKeyHeld(Key key)
        {
            return IsControlHeld(ControlFor(key)) || IsControlHeld(AlternateControlFor(key));
        }

        public bool IsAnyKeyHeld(Key[] keys)
        {
            if (keys == null || keys.Length == 0)
            {
                return false;
            }

            for (int index = 0; index < keys.Length; index++)
            {
                if (IsKeyHeld(keys[index]))
                {
                    return true;
                }
            }
            return false;
        }

        private static KeyControl ControlFor(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard == null ? null : keyboard[key];
        }

        private static KeyControl AlternateControlFor(Key key)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return null;
            }

            return key switch
            {
                Key.Numpad0 => keyboard[Key.Digit0],
                Key.Digit0 => keyboard[Key.Numpad0],
                _ => null
            };
        }

        private static bool IsControlPressedThisFrame(KeyControl control)
        {
            return control != null && control.wasPressedThisFrame;
        }

        private static bool IsControlReleasedThisFrame(KeyControl control)
        {
            return control != null && control.wasReleasedThisFrame;
        }

        private static bool IsControlHeld(KeyControl control)
        {
            return control != null && control.isPressed;
        }
    }
}
