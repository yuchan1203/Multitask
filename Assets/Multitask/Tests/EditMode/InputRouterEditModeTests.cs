using Multitask.Input;
using Multitask.Progress;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Tests.EditMode
{
    public sealed class InputRouterEditModeTests : InputTestFixture
    {
        [TearDown]
        public override void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
            base.TearDown();
        }

        [Test]
        public void AllowedGameplayKey_RecognizesRightShiftAndSpaceSeparately()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.rightShiftKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Release(keyboard.rightShiftKey);

            Press(keyboard.spaceKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Assert.That(router.IsKeyHeld(Key.RightShift), Is.False);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void AllowedGameplayKey_IgnoresUnboundKeysUntilRemapped()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.digit0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.digit0Key);
            Press(keyboard.leftShiftKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.leftShiftKey);

            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(rightShiftSlot: false, Key.Digit0, out _), Is.True);
            Press(keyboard.digit0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void IsAnyKeyHeld_AcceptsAnyKeyInSchemeSet()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.sKey);
            Assert.That(router.IsAnyKeyHeld(new[] { Key.W, Key.S }), Is.True);
            Assert.That(router.IsAnyKeyHeld(new[] { Key.A, Key.D }), Is.False);

            Object.DestroyImmediate(root);
        }
    }
}
