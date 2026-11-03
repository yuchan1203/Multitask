using System;
using Multitask.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class AccountCodeEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [Test]
        public void AccountCode_DefaultStateRoundTrips()
        {
            PlayerAccountState original = PlayerAccountState.CreateDefault();
            string code = AccountCodeCodec.Encode(original);

            Assert.That(code, Does.StartWith(AccountCodeCodec.Prefix));
            Assert.That(code.Length, Is.GreaterThan(AccountCodeCodec.Prefix.Length));
            Assert.That(code.Length, Is.LessThanOrEqualTo(AccountCodeCodec.MaxCodeLength));
            Assert.That(AccountCodeCodec.TryDecode(code, out PlayerAccountState restored, out AccountCodeError error), Is.True);
            Assert.That(error, Is.EqualTo(AccountCodeError.None));
            AssertEqualPayload(original, restored);
        }

        [Test]
        public void AccountCode_FixtureCountsSettingsAndKeysRoundTrip()
        {
            PlayerAccountState original = PlayerAccountState.CreateDefault();
            original.Get(1).plays = 4;
            original.Get(1).clears = 2;
            original.Get(5).plays = 1;
            original.actionRightShift = "Enter";
            original.actionSpace = "Tab";
            original.effectsVolume = 0.4f;
            original.effectsEnabled = false;
            original.musicVolume = 0.2f;
            original.fullscreen = true;
            original.resolutionIndex = 2;

            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(original), out PlayerAccountState restored, out _), Is.True);
            AssertEqualPayload(original, restored);
        }

        [Test]
        public void AccountState_OldPayloadWithHighContrastAndNoMusicVolumeReadsTheDefault()
        {
            PlayerAccountState old = JsonUtility.FromJson<PlayerAccountState>(
                "{\"v\":1,\"effectsVolume\":0.4,\"effectsEnabled\":true,\"highContrast\":true,\"fullscreen\":false,\"resolutionIndex\":1}");
            Assert.That(old, Is.Not.Null);
            Assert.That(old.effectsVolume, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(old.musicVolume, Is.EqualTo(PlayerAccountState.DefaultMusicVolume).Within(0.001f));
        }

        [Test]
        public void AccountCode_OutOfRangeMusicVolumeIsRejected()
        {
            PlayerAccountState state = PlayerAccountState.CreateDefault();
            state.musicVolume = 1.5f;
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(state), out _, out AccountCodeError error), Is.False);
            Assert.That(error, Is.EqualTo(AccountCodeError.Schema));
        }

        [Test]
        public void AccountCode_AcceptsWhitespaceLowercaseHyphensAndIloAliases()
        {
            PlayerAccountState original = PlayerAccountState.CreateDefault();
            original.Get(3).plays = 7;
            string code = AccountCodeCodec.Encode(original);
            string body = code.Substring(AccountCodeCodec.Prefix.Length);
            char[] aliased = body.ToCharArray();
            bool usedL = false;
            for (int index = 0; index < aliased.Length; index++)
            {
                if (aliased[index] == '0')
                {
                    aliased[index] = 'O';
                }
                else if (aliased[index] == '1')
                {
                    aliased[index] = usedL ? 'I' : 'L';
                    usedL = true;
                }
            }

            string messy = "  mt6-\n" + new string(aliased).ToLowerInvariant().Insert(Math.Min(4, aliased.Length), "-") + " \t";

            Assert.That(AccountCodeCodec.TryDecode(messy, out PlayerAccountState restored, out AccountCodeError error), Is.True, error.ToString());
            Assert.That(restored.Get(3).plays, Is.EqualTo(7));
        }

        [Test]
        public void AccountCode_OneCharacterFlipDoesNotReplaceStore()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.RecordPlay(1);
            store.RecordClear(1);
            store.RecordPlay(2);
            string before = store.ToJson();
            string code = AccountCodeCodec.Encode(store.State);
            char[] chars = code.ToCharArray();
            int flip = AccountCodeCodec.Prefix.Length;
            chars[flip] = chars[flip] == '2' ? '3' : '2';
            string damaged = new string(chars);

            Assert.That(TryApply(store, damaged, out AccountCodeError error), Is.False);
            Assert.That(error, Is.EqualTo(AccountCodeError.Checksum).Or.EqualTo(AccountCodeError.Decode));
            Assert.That(store.ToJson(), Is.EqualTo(before));
            Assert.That(store.Plays(1), Is.EqualTo(1));
            Assert.That(store.Clears(1), Is.EqualTo(1));
        }

        [Test]
        public void AccountCode_MissingPrefixIsRejectedWithoutReplacingStore()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.RecordPlay(4);
            string before = store.ToJson();
            string code = AccountCodeCodec.Encode(store.State);
            string body = code.Substring(AccountCodeCodec.Prefix.Length);

            Assert.That(TryApply(store, body, out AccountCodeError error), Is.False);
            Assert.That(error, Is.EqualTo(AccountCodeError.Prefix));
            Assert.That(store.ToJson(), Is.EqualTo(before));
        }

        [Test]
        public void AccountCode_FutureVersionIsRejected()
        {
            PlayerAccountState state = PlayerAccountState.CreateDefault();
            state.v = 99;
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(state), out _, out AccountCodeError error), Is.False);
            Assert.That(error, Is.EqualTo(AccountCodeError.Version));
        }

        [Test]
        public void AccountCode_Digit0RoundTripsAndDuplicateKeysAreRejected()
        {
            PlayerAccountState digit = PlayerAccountState.CreateDefault();
            digit.actionRightShift = "Digit0";
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(digit), out PlayerAccountState restored, out AccountCodeError digitError), Is.True);
            Assert.That(digitError, Is.EqualTo(AccountCodeError.None));
            Assert.That(restored.actionRightShift, Is.EqualTo("Digit0"));

            PlayerAccountState numpad = PlayerAccountState.CreateDefault();
            numpad.actionRightShift = "Digit0";
            numpad.actionSpace = "Numpad0";
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(numpad), out PlayerAccountState numpadRestored, out AccountCodeError numpadError), Is.True);
            Assert.That(numpadError, Is.EqualTo(AccountCodeError.None));
            Assert.That(numpadRestored.actionSpace, Is.EqualTo("Numpad0"));

            PlayerAccountState duplicate = PlayerAccountState.CreateDefault();
            duplicate.actionRightShift = "Space";
            duplicate.actionSpace = "Space";
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(duplicate), out _, out AccountCodeError duplicateError), Is.False);
            Assert.That(duplicateError, Is.EqualTo(AccountCodeError.Bindings));

            PlayerAccountState reserved = PlayerAccountState.CreateDefault();
            reserved.actionRightShift = "W";
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(reserved), out _, out AccountCodeError reservedError), Is.False);
            Assert.That(reservedError, Is.EqualTo(AccountCodeError.Bindings));
        }

        [Test]
        public void AccountCode_OutOfRangeSettingsAreRejected()
        {
            PlayerAccountState volume = PlayerAccountState.CreateDefault();
            volume.effectsVolume = 1.5f;
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(volume), out _, out AccountCodeError volumeError), Is.False);
            Assert.That(volumeError, Is.EqualTo(AccountCodeError.Schema));

            PlayerAccountState resolution = PlayerAccountState.CreateDefault();
            resolution.resolutionIndex = 9;
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(resolution), out _, out AccountCodeError resolutionError), Is.False);
            Assert.That(resolutionError, Is.EqualTo(AccountCodeError.Schema));
        }

        [Test]
        public void AccountCode_EmptyInputReportsEmpty()
        {
            Assert.That(AccountCodeCodec.TryDecode("   ", out _, out AccountCodeError error), Is.False);
            Assert.That(error, Is.EqualTo(AccountCodeError.Empty));
        }

        [Test]
        public void AccountCode_SuccessfulApplyReplacesIsolatedStore()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.RecordPlay(1);
            PlayerAccountState incoming = PlayerAccountState.CreateDefault();
            incoming.Get(1).plays = 8;
            incoming.Get(1).clears = 3;
            incoming.effectsVolume = 0.2f;

            Assert.That(TryApply(store, AccountCodeCodec.Encode(incoming), out AccountCodeError error), Is.True);
            Assert.That(error, Is.EqualTo(AccountCodeError.None));
            Assert.That(store.Plays(1), Is.EqualTo(8));
            Assert.That(store.Clears(1), Is.EqualTo(3));
            Assert.That(store.State.effectsVolume, Is.EqualTo(0.2f).Within(0.001f));
        }

        private static bool TryApply(PlayerAccountStore store, string code, out AccountCodeError error)
        {
            if (!AccountCodeCodec.TryDecode(code, out PlayerAccountState imported, out error))
            {
                return false;
            }

            store.ReplaceState(imported);
            return true;
        }

        private static void AssertEqualPayload(PlayerAccountState expected, PlayerAccountState actual)
        {
            Assert.That(actual, Is.Not.Null);
            Assert.That(actual.v, Is.EqualTo(expected.v));
            for (int sourceId = 1; sourceId <= PlayerAccountState.DifficultyCount; sourceId++)
            {
                Assert.That(actual.Get(sourceId).plays, Is.EqualTo(expected.Get(sourceId).plays), "plays " + sourceId);
                Assert.That(actual.Get(sourceId).clears, Is.EqualTo(expected.Get(sourceId).clears), "clears " + sourceId);
            }

            Assert.That(actual.actionRightShift, Is.EqualTo(expected.actionRightShift));
            Assert.That(actual.actionSpace, Is.EqualTo(expected.actionSpace));
            Assert.That(actual.effectsVolume, Is.EqualTo(expected.effectsVolume).Within(0.001f));
            Assert.That(actual.effectsEnabled, Is.EqualTo(expected.effectsEnabled));
            Assert.That(actual.musicVolume, Is.EqualTo(expected.musicVolume).Within(0.001f));
            Assert.That(actual.fullscreen, Is.EqualTo(expected.fullscreen));
            Assert.That(actual.resolutionIndex, Is.EqualTo(expected.resolutionIndex));
            Assert.That(actual.clientUpdatedAt, Is.EqualTo(expected.clientUpdatedAt));
        }
    }
}
