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

            Press(keyboard.numpad0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Release(keyboard.numpad0Key);

            Press(keyboard.spaceKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Assert.That(router.IsKeyHeld(Key.Numpad0), Is.False);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void AllowedGameplayKey_AcceptsBothZeroKeysByDefaultAndRespectsRemap()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.digit1Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.digit1Key);

            Press(keyboard.digit0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Release(keyboard.digit0Key);

            Press(keyboard.numpad0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Release(keyboard.numpad0Key);

            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(rightShiftSlot: true, Key.Digit1, out _), Is.True);

            Press(keyboard.digit1Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.True);
            Release(keyboard.digit1Key);

            Press(keyboard.numpad0Key);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.numpad0Key);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void ZeroBindingTreatsTopRowAndNumpadAsEquivalentForGameplayState()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterZeroAliasTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.digit0Key);
            Assert.That(router.WasKeyPressedThisFrame(Key.Numpad0), Is.True);
            Assert.That(router.IsKeyHeld(Key.Numpad0), Is.True);
            Release(keyboard.digit0Key);
            Assert.That(router.WasKeyReleasedThisFrame(Key.Numpad0), Is.True);

            Press(keyboard.numpad0Key);
            Assert.That(router.WasKeyPressedThisFrame(Key.Digit0), Is.True);
            Assert.That(router.IsKeyHeld(Key.Digit0), Is.True);
            Release(keyboard.numpad0Key);
            Assert.That(router.WasKeyReleasedThisFrame(Key.Digit0), Is.True);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void AllowedGameplayKey_IgnoresUnboundKeysUntilRemapped()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("InputRouterTest");
            InputRouter router = root.AddComponent<InputRouter>();

            Press(keyboard.leftShiftKey);
            Assert.That(router.AllowedGameplayKeyWasPressedThisFrame(), Is.False);
            Release(keyboard.leftShiftKey);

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
