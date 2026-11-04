using System;
using Multitask.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class ProgressEditModeTests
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
            Assert.That(restored.actionRightShift, Is.EqualTo("Numpad0"));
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
        public void DifficultyProgressPresentation_DetailShowsRulesCountsAndRecords()
        {
            string detail = DifficultyProgressPresentation.FormatDetail(100f, 10f, 1f, 3, 1, 87.2f, 7.34f);
            Assert.That(detail, Does.Contain("<b>기본 체력</b><pos=36%>100"));
            Assert.That(detail, Does.Contain("<b>버텨야 하는 시간</b><pos=36%>10초"));
            Assert.That(detail, Does.Contain("<b>물체 속도</b><pos=36%>1배"));
            Assert.That(detail, Does.Contain("<b>플레이</b><pos=36%>3회"));
            Assert.That(detail, Does.Contain("<b>클리어</b><pos=36%>1회"));
            Assert.That(detail, Does.Contain("<b>클리어 시 최고 체력</b><pos=36%>88 / 100"));
            Assert.That(detail, Does.Contain("<b>최고 생존 기록</b><pos=36%>7.3초"));
        }

        [Test]
        public void DifficultyProgressPresentation_DetailSaysNoRecordWhenNeverClearedOrSurvived()
        {
            string detail = DifficultyProgressPresentation.FormatDetail(40f, 90f, 1.25f, 0, 0, 0f, 0f);
            Assert.That(detail, Does.Contain("<b>클리어 시 최고 체력</b><pos=36%>기록 없음"));
            Assert.That(detail, Does.Contain("<b>최고 생존 기록</b><pos=36%>기록 없음"));
            Assert.That(detail, Does.Contain("1.25배"));
        }

        [Test]
        public void DifficultyProgressPresentation_LockedMessageNamesThePreviousDifficulty()
        {
            Assert.That(DifficultyProgressPresentation.FormatLockedMessage("쉬움"), Is.EqualTo("쉬움을(를) 클리어하면 열립니다"));
            Assert.That(DifficultyProgressPresentation.FormatLockedMessage(null), Is.EqualTo("이전 난이도를 클리어하세요"));
        }

        [Test]
        public void PlayerAccountStore_RecordClearKeepsTheMostHealthLeft()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            Assert.That(store.BestClearHealth(1), Is.Zero);
            store.RecordClear(1, 60f);
            store.RecordClear(1, 90f);
            store.RecordClear(1, 75f);
            Assert.That(store.Clears(1), Is.EqualTo(3));
            Assert.That(store.BestClearHealth(1), Is.EqualTo(90f));
            store.RecordClear(2);
            Assert.That(store.BestClearHealth(2), Is.Zero, "a clear without a health value records none");
        }

        [Test]
        public void PlayerAccountState_OldRecordsWithoutBestClearHealthReadAsNone()
        {
            PlayerAccountState old = JsonUtility.FromJson<PlayerAccountState>(
                "{\"v\":1,\"difficulties\":[{\"sourceId\":1,\"plays\":4,\"clears\":2,\"bestSeconds\":3.5}]}");
            old.EnsureDifficultySlots();
            Assert.That(old.Get(1).clears, Is.EqualTo(2));
            Assert.That(old.Get(1).bestClearHealth, Is.Zero);
            Assert.That(AccountCodeCodec.TryDecode(AccountCodeCodec.Encode(old), out PlayerAccountState restored, out _), Is.True);
            Assert.That(restored.Get(1).bestClearHealth, Is.Zero);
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
