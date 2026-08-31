using Multitask.Data;
using Multitask.Progress;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Multitask.Tests.EditMode
{
    public sealed class Phase6ActionKeyEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [Test]
        public void ActionKeyMap_RemapSpaceToEnterUpdatesHintStartKeyAndKeycap()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(rightShiftSlot: false, Key.Enter, out string error), Is.True, error);

            Assert.That(ActionKeyMap.SpaceKey, Is.EqualTo(Key.Enter));
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.Numpad0));
            Assert.That(MinigameControlUtility.StartKey(MinigameControlScheme.SpaceAction), Is.EqualTo(Key.Enter));
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.SpaceAction), Is.EqualTo(new[] { Key.Enter }));
            Assert.That(MinigameControlUtility.DefaultHint(MinigameControlScheme.SpaceAction), Is.EqualTo("ENTER"));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.SpaceAction), Is.EqualTo("ENTER"));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.RightShiftAction), Is.EqualTo("NUMPAD 0"));
            Assert.That(ActionKeyMap.ActionPairHint(), Does.Contain("ENTER").And.Contain("NUMPAD 0"));
        }

        [Test]
        public void ActionKeyMap_RemapSpaceToDigit0UpdatesHintStartKeyAndKeycap()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(rightShiftSlot: false, Key.Digit0, out string error), Is.True, error);

            Assert.That(ActionKeyMap.SpaceKey, Is.EqualTo(Key.Digit0));
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.Numpad0));
            Assert.That(MinigameControlUtility.StartKey(MinigameControlScheme.SpaceAction), Is.EqualTo(Key.Digit0));
            Assert.That(MinigameControlUtility.GameplayKeys(MinigameControlScheme.SpaceAction), Is.EqualTo(new[] { Key.Digit0 }));
            Assert.That(MinigameControlUtility.DefaultHint(MinigameControlScheme.SpaceAction), Is.EqualTo("0"));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.SpaceAction), Is.EqualTo("0"));
            Assert.That(ActionKeyMap.ActionPairHint(), Does.Contain("0").And.Contain("NUMPAD 0"));
        }

        [Test]
        public void ActionKeyMap_RejectsWasdArrowsEscapeAndDuplicateKeys()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(true, Key.W, out _), Is.False);
            Assert.That(store.TryBindAction(false, Key.LeftArrow, out _), Is.False);
            Assert.That(store.TryBindAction(true, Key.Escape, out _), Is.False);
            Assert.That(store.TryBindAction(true, Key.Space, out _), Is.False);
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.Numpad0));
            Assert.That(ActionKeyMap.SpaceKey, Is.EqualTo(Key.Space));
        }

        [Test]
        public void ActionKeyMap_DefaultActionAIsNumpad0AndCanRemapBackToRightShift()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.State.actionRightShift, Is.EqualTo("Numpad0"));
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.Numpad0));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.RightShiftAction), Is.EqualTo("NUMPAD 0"));

            Assert.That(store.TryBindAction(true, Key.RightShift, out string error), Is.True, error);
            Assert.That(store.State.actionRightShift, Is.EqualTo("RightShift"));
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.RightShift));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.RightShiftAction), Is.EqualTo("RIGHT SHIFT"));
        }

        [Test]
        public void ActionKeyMap_AcceptsLettersDigitsAndNumpadOutsideReservedSet()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(true, Key.G, out _), Is.True);
            Assert.That(store.TryBindAction(false, Key.Numpad0, out _), Is.True);
            Assert.That(ActionKeyMap.RightShiftKey, Is.EqualTo(Key.G));
            Assert.That(ActionKeyMap.SpaceKey, Is.EqualTo(Key.Numpad0));
            Assert.That(ActionKeyMap.DisplayName(Key.Numpad0), Is.EqualTo("NUMPAD 0"));
        }

        [Test]
        public void ActionKeyMap_LogicalBandsStayDistinctAfterRemap()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(true, Key.Tab, out _), Is.True);
            Assert.That(store.TryBindAction(false, Key.E, out _), Is.True);

            Assert.That(MinigameControlUtility.Channels(MinigameControlScheme.RightShiftAction),
                Is.EqualTo(InputChannel.RightShift));
            Assert.That(MinigameControlUtility.Channels(MinigameControlScheme.SpaceAction),
                Is.EqualTo(InputChannel.Space));
            Assert.That(MinigameControlUtility.StartKey(MinigameControlScheme.RightShiftAction), Is.EqualTo(Key.Tab));
            Assert.That(MinigameControlUtility.StartKey(MinigameControlScheme.SpaceAction), Is.EqualTo(Key.E));
        }

        [Test]
        public void ResolvedControlHint_ReplacesSerializedSpaceAndShiftTokens()
        {
            var definition = UnityEngine.ScriptableObject.CreateInstance<MinigameDefinition>();
            definition.ConfigureLegacyVariant("jump-space", "점프", "jump", MinigameModuleKind.Jump,
                MinigameControlScheme.SpaceAction, 43, "SPACE로 장애물을 뛰어넘으세요");
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.TryBindAction(false, Key.Enter, out _);

            string hint = MinigameControlUtility.ResolvedControlHint(definition);
            Assert.That(hint, Does.Contain("ENTER"));
            Assert.That(hint.ToUpperInvariant(), Does.Not.Contain("SPACE"));
            UnityEngine.Object.DestroyImmediate(definition);
        }

        [Test]
        public void ResolvedDisplayName_ReplacesSerializedRightShiftTokenAfterRemap()
        {
            var definition = UnityEngine.ScriptableObject.CreateInstance<MinigameDefinition>();
            definition.ConfigureLegacyVariant("jump-right-shift", "점프 · RIGHT SHIFT", "jump", MinigameModuleKind.Jump,
                MinigameControlScheme.RightShiftAction, 36, "RIGHT SHIFT로 장애물을 뛰어넘으세요");
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.TryBindAction(true, Key.Enter, out string error), Is.True, error);

            Assert.That(MinigameControlUtility.ResolvedDisplayName(definition), Is.EqualTo("점프 · ENTER"));
            Assert.That(MinigameControlUtility.ResolvedControlHint(definition), Does.Contain("ENTER"));
            Assert.That(MinigameControlUtility.ResolvedControlHint(definition).ToUpperInvariant(), Does.Not.Contain("RIGHT SHIFT"));
            Assert.That(SessionHudPresenter.KeycapLabelFor(MinigameControlScheme.RightShiftAction), Is.EqualTo("ENTER"));
            UnityEngine.Object.DestroyImmediate(definition);
        }
    }
}
