using System;
using Multitask.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class Phase6ProgressEditModeTests
    {
        [Test]
        public void PlayerAccountStore_ParseEmptyOrUnknownVersionReturnsZeroCounts()
        {
            Assert.That(PlayerAccountStore.Parse(null).Get(1).plays, Is.EqualTo(0));
            Assert.That(PlayerAccountStore.Parse(string.Empty).Get(3).clears, Is.EqualTo(0));
            Assert.That(PlayerAccountStore.Parse("not-json").Get(1).plays, Is.EqualTo(0));
            Assert.That(PlayerAccountStore.Parse("{\"v\":99}").Get(1).plays, Is.EqualTo(0));
        }

        [Test]
        public void PlayerAccountStore_RecordPlayAndClearStayOnSourceId()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.RecordPlay(4);
            store.RecordPlay(4);
            store.RecordClear(4);
            store.RecordPlay(0);
            store.RecordClear(7);

            Assert.That(store.Plays(4), Is.EqualTo(2));
            Assert.That(store.Clears(4), Is.EqualTo(1));
            Assert.That(store.Plays(1), Is.EqualTo(0));
            Assert.That(store.Clears(5), Is.EqualTo(0));
            Assert.That(store.Plays(0), Is.EqualTo(0));
        }

        [Test]
        public void PlayerAccountStore_JsonRoundTripKeepsCountsAndDefaultBindings()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            store.RecordPlay(1);
            store.RecordClear(1);
            store.RecordPlay(6);

            PlayerAccountState restored = PlayerAccountStore.Parse(store.ToJson());
            Assert.That(restored.v, Is.EqualTo(PlayerAccountState.CurrentSchemaVersion));
            Assert.That(restored.Get(1).plays, Is.EqualTo(1));
            Assert.That(restored.Get(1).clears, Is.EqualTo(1));
            Assert.That(restored.Get(6).plays, Is.EqualTo(1));
            Assert.That(restored.actionRightShift, Is.EqualTo("RightShift"));
            Assert.That(restored.actionSpace, Is.EqualTo("Space"));
            Assert.That(restored.effectsVolume, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(restored.effectsEnabled, Is.True);
            Assert.That(restored.clientUpdatedAt, Is.GreaterThan(0));
        }

        [Test]
        public void PlayerAccountStore_PersistsThroughPlayerPrefsKey()
        {
            string key = "multitask.account.test." + Guid.NewGuid().ToString("N");
            PlayerPrefs.DeleteKey(key);
            try
            {
                PlayerAccountStore first = PlayerAccountStore.LoadPersistent(key);
                first.RecordPlay(2);
                first.RecordPlay(2);
                first.RecordClear(2);

                PlayerAccountStore second = PlayerAccountStore.LoadPersistent(key);
                Assert.That(second.Plays(2), Is.EqualTo(2));
                Assert.That(second.Clears(2), Is.EqualTo(1));
                Assert.That(second.Plays(1), Is.EqualTo(0));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void PlayerAccountStore_IsolateInMemoryStopsWritingPrefs()
        {
            string key = "multitask.account.test." + Guid.NewGuid().ToString("N");
            PlayerPrefs.DeleteKey(key);
            try
            {
                PlayerAccountStore store = PlayerAccountStore.LoadPersistent(key);
                store.RecordPlay(3);
                store.IsolateInMemory();
                store.RecordPlay(3);
                store.RecordClear(3);

                PlayerAccountStore reloaded = PlayerAccountStore.LoadPersistent(key);
                Assert.That(reloaded.Plays(3), Is.EqualTo(1));
                Assert.That(reloaded.Clears(3), Is.EqualTo(0));
                Assert.That(store.Plays(3), Is.EqualTo(1));
                Assert.That(store.Clears(3), Is.EqualTo(1));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void DifficultyProgressPresentation_UnlockedLabelIncludesCounts()
        {
            string label = DifficultyProgressPresentation.FormatUnlocked("쉬움", 5f, 20f, 3, 1);
            Assert.That(label, Is.EqualTo("쉬움\nHP 5 | 20초\n플레이 3 · 클리어 1"));
        }

        [Test]
        public void DifficultyProgressPresentation_LockedLabelAsksToClearPrevious()
        {
            string label = DifficultyProgressPresentation.FormatLocked("보통");
            Assert.That(label, Is.EqualTo("보통 | 잠김\n이전 난이도를 클리어하세요"));
        }

        [Test]
        public void PlayerAccountStore_UnlocksNextDifficultyOnlyAfterPreviousClear()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.IsUnlocked(1), Is.True);
            Assert.That(store.IsUnlocked(2), Is.False);
            Assert.That(store.IsUnlocked(6), Is.False);

            store.RecordPlay(1);
            Assert.That(store.IsUnlocked(2), Is.False);

            store.RecordClear(1);
            Assert.That(store.IsUnlocked(2), Is.True);
            Assert.That(store.IsUnlocked(3), Is.False);

            store.RecordClear(4);
            Assert.That(store.IsUnlocked(5), Is.True);
            Assert.That(store.IsUnlocked(6), Is.False);

            store.RecordClear(5);
            Assert.That(store.IsUnlocked(6), Is.True);
        }
    }
}
