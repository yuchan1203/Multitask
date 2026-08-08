using UnityEngine;
using UnityEngine.InputSystem;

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
    }
}
