using Multitask.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Tests.EditMode
{
    public sealed class InputRouterEditModeTests : InputTestFixture
    {
        [Test]
        public void AllowedGameplayKey_RecognizesRightShiftInputSystemEvent()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.rightShiftKey);

            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Object.DestroyImmediate(root);
        }

        [Test]
        public void AllowedGameplayKey_RejectsForbiddenKeyboardInputs()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.spaceKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.spaceKey);
            Press(keyboard.digit0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.digit0Key);
            Press(keyboard.leftShiftKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);

            Object.DestroyImmediate(root);
        }
    }
}
