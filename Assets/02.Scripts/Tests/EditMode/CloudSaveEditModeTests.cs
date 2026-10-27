using System;
using System.Reflection;
using Multitask.Cloud;
using Multitask.Core;
using Multitask.Progress;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Multitask.Tests.EditMode
{
    public sealed class CloudSaveEditModeTests
    {
        private GameObject host;

        private const string TestCloudKeyPrefix = "multitask.tests.cloud.";

        [SetUp]
        public void SetUp()
        {
            CloudSessionStore.UseKeyPrefixForTests(TestCloudKeyPrefix);
            CloudSessionStore.Clear();
            PlayerAccountStore.ResetClockForTests();
            ActionKeyMap.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CloudSessionStore.Clear();
            CloudSessionStore.UseKeyPrefixForTests(null);
            PlayerAccountStore.ResetClockForTests();
            ActionKeyMap.ResetToDefaults();
            if (host != null)
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PlayerAccountState_DefaultIsCloudDefaultEvenIfScreenFieldsDiffer()
        {
            PlayerAccountState state = PlayerAccountState.CreateDefault();
            state.fullscreen = true;
            state.resolutionIndex = 2;
            Assert.That(state.IsCloudDefault(), Is.True);
            state.Get(1).plays = 1;
            Assert.That(state.IsCloudDefault(), Is.False);
        }

        [Test]
        public void PlayerAccountStore_LocalOnlySaveDoesNotRaiseCloudEvent()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            int uploads = 0;
            store.SavedForCloud += () => uploads++;
            store.Save(AccountSaveKind.LocalOnly);
            Assert.That(uploads, Is.EqualTo(0));
            store.RecordPlay(1);
            Assert.That(uploads, Is.EqualTo(1));
            Assert.That(store.State.clientUpdatedAt, Is.GreaterThan(0));
        }

        [Test]
        public void CloudSessionStore_DefaultDoesNotPersistOrRestore()
        {
            CloudAuthSession session = Session();
            CloudSessionStore.SetRememberSession(false);
            CloudSessionStore.Save(session);

            Assert.That(CloudSessionStore.RememberSession, Is.False);
            Assert.That(CloudSessionStore.Load(), Is.Null);
        }

        [Test]
        public void CloudSessionStore_OptInRestoresSession()
        {
            CloudSessionStore.SetRememberSession(true);
            CloudSessionStore.Save(Session());

            CloudAuthSession restored = CloudSessionStore.Load();
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.AccessToken, Is.EqualTo("access-token"));
            Assert.That(restored.RefreshToken, Is.EqualTo("refresh-token"));
        }

        [Test]
        public void PlayerAccountStore_MigratesLegacyJsonWithoutClientUpdatedAt()
        {
            string key = "multitask.account.test." + Guid.NewGuid().ToString("N");
            PlayerPrefs.DeleteKey(key);
            try
            {
                const string legacy =
                    "{\"v\":1,\"difficulties\":[{\"sourceId\":1,\"plays\":4,\"clears\":1}],\"actionRightShift\":\"RightShift\",\"actionSpace\":\"Space\",\"effectsVolume\":0.65,\"effectsEnabled\":true}";
                PlayerPrefs.SetString(key, legacy);
                PlayerPrefs.Save();

                PlayerAccountStore store = PlayerAccountStore.LoadPersistent(key);
                Assert.That(store.Plays(1), Is.EqualTo(4));
                Assert.That(store.Clears(1), Is.EqualTo(1));
                Assert.That(store.State.clientUpdatedAt, Is.GreaterThan(0));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void PlayerAccountStore_DoesNotMigrateEmptyDefault()
        {
            string key = "multitask.account.test." + Guid.NewGuid().ToString("N");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            try
            {
                PlayerAccountStore store = PlayerAccountStore.LoadPersistent(key);
                Assert.That(store.State.IsCloudDefault(), Is.True);
                Assert.That(store.State.clientUpdatedAt, Is.EqualTo(0));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void CloudConflict_DefaultLocalDoesNotUploadWhenCloudMissing()
        {
            CloudConflictDecision decision = CloudConflictResolver.Resolve(PlayerAccountState.CreateDefault(), null);
            Assert.That(decision.Action, Is.EqualTo(CloudConflictAction.NoOp));
        }

        [Test]
        public void CloudConflict_RealLocalUploadsWhenCloudMissing()
        {
            PlayerAccountState local = PlayerAccountState.CreateDefault();
            local.Get(2).plays = 1;
            local.clientUpdatedAt = 50;
            CloudConflictDecision decision = CloudConflictResolver.Resolve(local, null);
            Assert.That(decision.Action, Is.EqualTo(CloudConflictAction.UploadLocal));
        }

        [Test]
        public void CloudConflict_DefaultLocalAppliesCloud()
        {
            CloudSaveRecord cloud = Record(100);
            CloudConflictDecision decision = CloudConflictResolver.Resolve(PlayerAccountState.CreateDefault(), cloud);
            Assert.That(decision.Action, Is.EqualTo(CloudConflictAction.ApplyCloud));
            Assert.That(decision.Cloud, Is.SameAs(cloud));
        }

        [Test]
        public void CloudConflict_NewerLocalUploads_NewerCloudApplies_TieIsNoOp()
        {
            PlayerAccountState local = PlayerAccountState.CreateDefault();
            local.Get(1).plays = 1;
            local.clientUpdatedAt = 5_000;
            Assert.That(CloudConflictResolver.Resolve(local, Record(1_000)).Action, Is.EqualTo(CloudConflictAction.UploadLocal));
            Assert.That(CloudConflictResolver.Resolve(local, Record(9_000)).Action, Is.EqualTo(CloudConflictAction.ApplyCloud));
            Assert.That(CloudConflictResolver.Resolve(local, Record(5_400)).Action, Is.EqualTo(CloudConflictAction.NoOp));
        }

        [Test]
        public void CloudConflict_ParsesSupabaseTimestamps()
        {
            Assert.That(CloudConflictResolver.TryParseUtcMs("2026-08-29T12:00:00.000Z", out long ms), Is.True);
            Assert.That(ms, Is.GreaterThan(0));
        }

        [Test]
        public void SupabaseResponse_InvalidTimestampIsParseFailure()
        {
            MethodInfo parse = typeof(SupabaseRestBackend).GetMethod(
                "ParseGet",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(parse, Is.Not.Null);

            CloudResult<CloudSaveRecord> parsed = default;
            var completed = new Action<CloudResult<CloudSaveRecord>>(result => parsed = result);
            const string payload = "[{\"save_data\":{\"v\":1},\"updated_at\":\"not-a-timestamp\"}]";
            parse.Invoke(null, new object[] { CloudResult<string>.Success(payload), completed });

            Assert.That(parsed.Kind, Is.EqualTo(CloudKind.Parse));
            Assert.That(parsed.Value, Is.Null);
        }

        [Test]
        public void SupabaseResponse_NewerSchemaVersionIsRejected()
        {
            MethodInfo parse = typeof(SupabaseRestBackend).GetMethod(
                "ParseGet",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(parse, Is.Not.Null);

            CloudResult<CloudSaveRecord> parsed = default;
            var completed = new Action<CloudResult<CloudSaveRecord>>(result => parsed = result);
            string payload = "[{\"save_data\":{\"v\":" + (PlayerAccountState.CurrentSchemaVersion + 1) +
                             "},\"updated_at\":\"2026-10-27T00:00:00Z\"}]";
            parse.Invoke(null, new object[] { CloudResult<string>.Success(payload), completed });

            Assert.That(parsed.Kind, Is.EqualTo(CloudKind.UnsupportedVersion));
            Assert.That(parsed.Value, Is.Null);
        }

        [Test]
        public void CloudSessionStore_TestsUseScratchKeys()
        {
            Assert.That(CloudSessionStore.AccessKey, Does.StartWith(TestCloudKeyPrefix));
            Assert.That(CloudSessionStore.AccessKey, Does.Not.StartWith(CloudSessionStore.DefaultKeyPrefix));
        }

        [Test]
        public void LateCloudGet_AfterLogout_IsIgnored()
        {
            PlayerAccountState cloudState = PlayerAccountState.CreateDefault();
            cloudState.Get(1).plays = 9;
            var delayed = new DelayedGetBackend(Record(9_000, cloudState));
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, delayed);

            sync.Login(delayed.ExpectedEmail, delayed.ExpectedPassword);
            Assert.That(delayed.HasPendingGet, Is.True);
            sync.Logout();

            delayed.CompleteGet();
            Assert.That(sync.HasSession, Is.False);
            Assert.That(store.Plays(1), Is.EqualTo(0), "A GET from a signed-out session must not replace local progress.");
            Assert.That(delayed.UpsertCount, Is.EqualTo(0));
        }

        [Test]
        public void LateCloudGet_AfterRelogin_DoesNotApplyTwice()
        {
            PlayerAccountState cloudState = PlayerAccountState.CreateDefault();
            cloudState.Get(1).plays = 9;
            var delayed = new DelayedGetBackend(Record(9_000, cloudState));
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, delayed);

            sync.Login(delayed.ExpectedEmail, delayed.ExpectedPassword);
            sync.Logout();
            sync.Login(delayed.ExpectedEmail, delayed.ExpectedPassword);
            Assert.That(delayed.GetCount, Is.EqualTo(2));

            delayed.CompleteGet();
            Assert.That(sync.HasSession, Is.True);
            Assert.That(store.Plays(1), Is.EqualTo(9));
        }

        [Test]
        public void GuestPlay_DoesNotCallBackend()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            store.RecordPlay(1);
            store.RecordClear(1);
            Assert.That(mock.LoginCount, Is.EqualTo(0));
            Assert.That(mock.GetCount, Is.EqualTo(0));
            Assert.That(mock.UpsertCount, Is.EqualTo(0));
            Assert.That(sync.HasSession, Is.False);
        }

        [Test]
        public void Login_DefaultLocalAndEmptyCloud_DoesNotUpsert()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            sync.Login(mock.ExpectedEmail, mock.ExpectedPassword);
            Assert.That(sync.HasSession, Is.True);
            Assert.That(mock.GetCount, Is.EqualTo(1));
            Assert.That(mock.UpsertCount, Is.EqualTo(0));
        }

        [Test]
        public void Login_DefaultLocalAppliesCloudWithoutReupload()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountState cloudState = PlayerAccountState.CreateDefault();
            cloudState.Get(1).plays = 9;
            cloudState.Get(1).clears = 2;
            mock.Stored = Record(8_000, cloudState);
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            sync.Login(mock.ExpectedEmail, mock.ExpectedPassword);
            Assert.That(store.Plays(1), Is.EqualTo(9));
            Assert.That(store.Clears(1), Is.EqualTo(2));
            Assert.That(store.State.clientUpdatedAt, Is.EqualTo(8_000));
            Assert.That(mock.UpsertCount, Is.EqualTo(0));
        }

        [Test]
        public void InitialSync_DoesNotUploadBeforeNewerCloudDecision()
        {
            PlayerAccountStore.ClockMs = () => 5_000;
            PlayerAccountState cloudState = PlayerAccountState.CreateDefault();
            cloudState.Get(1).plays = 9;
            var delayed = new DelayedGetBackend(Record(9_000, cloudState));
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, delayed);

            sync.Login(delayed.ExpectedEmail, delayed.ExpectedPassword);
            Assert.That(delayed.GetCount, Is.EqualTo(1));
            Assert.That(delayed.HasPendingGet, Is.True);

            store.RecordPlay(1);
            Assert.That(delayed.UpsertCount, Is.EqualTo(0),
                "Initial cloud GET must finish before a queued local save can upload.");

            delayed.CompleteGet();
            Assert.That(store.Plays(1), Is.EqualTo(9));
            Assert.That(store.State.clientUpdatedAt, Is.EqualTo(9_000));
            Assert.That(delayed.UpsertCount, Is.EqualTo(0));
        }

        [Test]
        public void SignedIn_RecordPlayUpserts()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            sync.Login(mock.ExpectedEmail, mock.ExpectedPassword);
            int getsAfterLogin = mock.GetCount;
            store.RecordPlay(3);
            Assert.That(mock.GetCount, Is.EqualTo(getsAfterLogin));
            Assert.That(mock.UpsertCount, Is.EqualTo(1));
        }

        [Test]
        public void LocalOnlySave_DoesNotUpsertWhileSignedIn()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CreateSync(store, mock);
            host.GetComponent<CloudSyncService>().Login(mock.ExpectedEmail, mock.ExpectedPassword);
            int upserts = mock.UpsertCount;
            store.Save(AccountSaveKind.LocalOnly);
            Assert.That(mock.UpsertCount, Is.EqualTo(upserts));
        }

        [Test]
        public void RefreshSettingsUi_DoesNotUpsertWhileSignedIn()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            sync.Login(mock.ExpectedEmail, mock.ExpectedPassword);
            int upserts = mock.UpsertCount;

            GameSettingsService settings = host.AddComponent<GameSettingsService>();
            GameUiPresenter presenter = new(new M3UiView(), settings, store);
            presenter.RefreshSettingsUi();

            Assert.That(mock.UpsertCount, Is.EqualTo(upserts));
        }

        [Test]
        public void PlayerAccountStore_BindingSameActionKeyDoesNotRaiseCloudEvent()
        {
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            int uploads = 0;
            store.SavedForCloud += () => uploads++;

            Assert.That(store.TryBindAction(true, Key.Numpad0, out string error), Is.True);
            Assert.That(error, Is.Empty);
            Assert.That(uploads, Is.EqualTo(0));
        }

        [Test]
        public void WrongPassword_DoesNotCreateSession()
        {
            MockCloudSaveBackend mock = new();
            PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
            CloudSyncService sync = CreateSync(store, mock);
            sync.Login("nope@example.com", "nope");
            Assert.That(sync.HasSession, Is.False);
            Assert.That(mock.GetCount, Is.EqualTo(0));
        }

        [Test]
        public void CloudUserMessages_StayNonTechnical()
        {
            Assert.That(CloudUserMessages.Guest, Is.EqualTo("로그인하지 않음"));
            Assert.That(CloudUserMessages.For(CloudKind.InvalidCredentials), Does.Contain("이메일"));
            Assert.That(CloudUserMessages.For(CloudKind.Network), Does.Contain("클라우드"));
            Assert.That(CloudUserMessages.Status(false, "a@b.c", "x"), Is.EqualTo(CloudUserMessages.Guest));
            Assert.That(CloudUserMessages.Status(true, "a@b.c", "t"), Is.EqualTo("a@b.c | t"));
        }

        private CloudSyncService CreateSync(PlayerAccountStore store, ICloudSaveBackend backend)
        {
            host = new GameObject("CloudSyncTestHost");
            CloudSyncService sync = host.AddComponent<CloudSyncService>();
            sync.Bind(store, _ => { }, _ => { }, backend);
            return sync;
        }

        private sealed class DelayedGetBackend : ICloudSaveBackend
        {
            private readonly CloudSaveRecord result;
            private readonly System.Collections.Generic.Queue<Action<CloudResult<CloudSaveRecord>>> pendingGets = new();

            public DelayedGetBackend(CloudSaveRecord result)
            {
                this.result = result;
            }

            public bool IsConfigured => true;
            public string ExpectedEmail => "delayed@example.com";
            public string ExpectedPassword => "password";
            public int GetCount { get; private set; }
            public int UpsertCount { get; private set; }
            public bool HasPendingGet => pendingGets.Count > 0;

            public void Login(string email, string password, Action<CloudResult<CloudAuthSession>> completed)
            {
                if (email != ExpectedEmail || password != ExpectedPassword)
                {
                    completed(CloudResult<CloudAuthSession>.Fail(CloudKind.InvalidCredentials));
                    return;
                }

                completed(CloudResult<CloudAuthSession>.Success(new CloudAuthSession
                {
                    AccessToken = "delayed-access",
                    RefreshToken = "delayed-refresh",
                    Email = email,
                    AccessExpiresAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 60_000
                }));
            }

            public void Refresh(string refreshToken, Action<CloudResult<CloudAuthSession>> completed)
            {
                completed(CloudResult<CloudAuthSession>.Fail(CloudKind.SessionExpired));
            }

            public void GetSave(
                string accessToken,
                string gameId,
                Action<CloudResult<CloudSaveRecord>> completed)
            {
                GetCount++;
                pendingGets.Enqueue(completed);
            }

            // Completes every pending GET in request order, stale ones included.
            public void CompleteGet()
            {
                while (pendingGets.Count > 0)
                {
                    pendingGets.Dequeue().Invoke(CloudResult<CloudSaveRecord>.Success(result));
                }
            }

            public void UpsertSave(
                string accessToken,
                string gameId,
                PlayerAccountState saveData,
                Action<CloudResult<CloudSaveRecord>> completed)
            {
                UpsertCount++;
                completed(CloudResult<CloudSaveRecord>.Success(result));
            }

            public void Logout(string accessToken)
            {
            }
        }

        private static CloudSaveRecord Record(long updatedAt, PlayerAccountState state = null)
        {
            PlayerAccountState data = state ?? PlayerAccountState.CreateDefault();
            data.EnsureDifficultySlots();
            return new CloudSaveRecord
            {
                SaveData = data,
                UpdatedAtUnixMs = updatedAt,
                UpdatedAtRaw = DateTimeOffset.FromUnixTimeMilliseconds(updatedAt).ToString("o")
            };
        }

        private static CloudAuthSession Session()
        {
            return new CloudAuthSession
            {
                AccessToken = "access-token",
                RefreshToken = "refresh-token",
                Email = "test@example.com",
                AccessExpiresAtUnixMs = 123
            };
        }
    }
}
