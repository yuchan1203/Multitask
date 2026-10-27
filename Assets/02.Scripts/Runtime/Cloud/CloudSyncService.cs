using System;
using Multitask.Progress;
using UnityEngine;

namespace Multitask.Cloud
{
    [DisallowMultipleComponent]
    public sealed class CloudSyncService : MonoBehaviour
    {
        [SerializeField] private SupabaseConfig config;

        private ICloudSaveBackend backend;
        private PlayerAccountStore accountStore;
        private GameSettingsServiceHook settingsApply;
        private Action<string> onFeedback;
        private CloudAuthSession session;
        private bool uploadQueued;
        private bool uploadInFlight;
        private bool syncInFlight;
        private bool cloudBaselineResolved;
        // Bumped on Bind/Logout so callbacks from an earlier session are dropped.
        private int sessionEpoch;

        public bool HasSession => session != null && !string.IsNullOrEmpty(session.AccessToken);
        public bool RememberSession => CloudSessionStore.RememberSession;
        public string SignedInEmail => HasSession ? session.Email : string.Empty;
        public string LastFeedback { get; private set; } = string.Empty;
        public string LastSyncLabel { get; private set; } = string.Empty;
        public ICloudSaveBackend Backend => backend;

        public delegate void GameSettingsServiceHook(PlayerAccountState state);

        public void Bind(
            PlayerAccountStore store,
            GameSettingsServiceHook applySettings,
            Action<string> feedback,
            ICloudSaveBackend injected = null)
        {
            if (accountStore != null)
            {
                accountStore.SavedForCloud -= NotifyLocalSave;
            }

            accountStore = store;
            settingsApply = applySettings;
            onFeedback = feedback;
            backend = injected ?? CreateBackend();
            sessionEpoch++;
            uploadQueued = false;
            uploadInFlight = false;
            syncInFlight = false;
            cloudBaselineResolved = false;
            if (accountStore != null)
            {
                accountStore.SavedForCloud += NotifyLocalSave;
            }

            session = CloudSessionStore.Load();
            if (HasSession && backend != null && backend.IsConfigured)
            {
                SyncFromCloud();
            }
            else
            {
                SetFeedback(string.Empty);
            }
        }

        private ICloudSaveBackend CreateBackend()
        {
            if (config == null)
            {
                config = Resources.Load<SupabaseConfig>("SupabaseSecrets");
            }

            if (config == null)
            {
                config = Resources.Load<SupabaseConfig>("SupabaseConfig");
            }

            return new SupabaseRestBackend(this, config);
        }

        public void Login(string email, string password, bool rememberSession = false)
        {
            if (backend == null || accountStore == null)
            {
                SetFeedback(CloudUserMessages.For(CloudKind.NotConfigured));
                return;
            }

            if (syncInFlight)
            {
                return;
            }

            CloudSessionStore.SetRememberSession(rememberSession);
            cloudBaselineResolved = false;
            syncInFlight = true;
            int epoch = sessionEpoch;
            backend.Login(email, password, result =>
            {
                if (epoch != sessionEpoch)
                {
                    return;
                }

                syncInFlight = false;
                if (!result.Ok)
                {
                    SetFeedback(CloudUserMessages.For(result.Kind));
                    return;
                }

                session = result.Value;
                CloudSessionStore.Save(session);
                SetFeedback(CloudUserMessages.LoggedIn);
                SyncFromCloud();
            });
        }

        public void Logout()
        {
            if (backend != null && HasSession)
            {
                backend.Logout(session.AccessToken);
            }

            session = null;
            sessionEpoch++;
            uploadQueued = false;
            uploadInFlight = false;
            syncInFlight = false;
            cloudBaselineResolved = false;
            CloudSessionStore.Clear();
            LastSyncLabel = string.Empty;
            SetFeedback(CloudUserMessages.LoggedOut);
        }

        public void SetRememberSession(bool enabled)
        {
            CloudSessionStore.SetRememberSession(enabled);
            if (enabled && HasSession)
            {
                CloudSessionStore.Save(session);
            }
        }

        public void NotifyLocalSave()
        {
            if (!HasSession || accountStore == null)
            {
                return;
            }

            uploadQueued = true;
            TryDrainUpload();
        }

        public void SyncFromCloud()
        {
            if (!HasSession || backend == null || accountStore == null || syncInFlight)
            {
                return;
            }

            cloudBaselineResolved = false;
            syncInFlight = true;
            RequestCloudSave(retryAfterRefresh: true);
        }

        private void RequestCloudSave(bool retryAfterRefresh)
        {
            int epoch = sessionEpoch;
            WithFreshToken(token =>
            {
                backend.GetSave(token, CloudGameIds.Multitask1, get =>
                {
                    if (epoch != sessionEpoch)
                    {
                        return;
                    }

                    if (!get.Ok && get.Kind == CloudKind.SessionExpired && retryAfterRefresh &&
                        !string.IsNullOrEmpty(session?.RefreshToken))
                    {
                        RequestCloudSave(retryAfterRefresh: false);
                        return;
                    }

                    if (!get.Ok)
                    {
                        syncInFlight = false;
                        SetFeedback(CloudUserMessages.For(get.Kind));
                        if (get.Kind == CloudKind.SessionExpired)
                        {
                            Logout();
                        }

                        return;
                    }

                    ApplyDecision(CloudConflictResolver.Resolve(accountStore.State, get.Value));
                    cloudBaselineResolved = true;
                    syncInFlight = false;
                    TryDrainUpload();
                });
            }, forceRefresh: !retryAfterRefresh, failed: () =>
            {
                if (epoch == sessionEpoch)
                {
                    syncInFlight = false;
                }
            });
        }

        private void ApplyDecision(CloudConflictDecision decision)
        {
            switch (decision.Action)
            {
                case CloudConflictAction.NoOp:
                    LastSyncLabel = decision.Cloud != null
                        ? FormatSync(decision.Cloud.UpdatedAtUnixMs)
                        : CloudUserMessages.NoCloudRow;
                    onFeedback?.Invoke(LastFeedback);
                    break;
                case CloudConflictAction.UploadLocal:
                    NotifyLocalSave();
                    break;
                case CloudConflictAction.ApplyCloud:
                    // Do not turn a save queued while the initial GET was pending
                    // into a redundant upload of the cloud snapshot that just won.
                    uploadQueued = false;
                    ApplyCloudBlob(decision.Cloud);
                    break;
            }
        }

        private void ApplyCloudBlob(CloudSaveRecord cloud)
        {
            if (cloud?.SaveData == null || accountStore == null)
            {
                return;
            }

            PlayerAccountState incoming = cloud.SaveData;
            incoming.EnsureDifficultySlots();
            incoming.clientUpdatedAt = cloud.UpdatedAtUnixMs;
            accountStore.ReplaceState(incoming, AccountSaveKind.LocalOnly);
            settingsApply?.Invoke(incoming);
            LastSyncLabel = FormatSync(cloud.UpdatedAtUnixMs);
            SetFeedback(CloudUserMessages.LoggedIn);
        }

        private void TryDrainUpload()
        {
            if (!uploadQueued || uploadInFlight || syncInFlight || !cloudBaselineResolved ||
                !HasSession || accountStore == null)
            {
                return;
            }

            uploadQueued = false;
            uploadInFlight = true;
            PlayerAccountState snapshot = PlayerAccountStore.Parse(accountStore.ToJson());
            UploadSnapshot(snapshot, retryAfterRefresh: true);
        }

        private void UploadSnapshot(PlayerAccountState snapshot, bool retryAfterRefresh)
        {
            int epoch = sessionEpoch;
            WithFreshToken(token =>
            {
                backend.UpsertSave(token, CloudGameIds.Multitask1, snapshot, result =>
                {
                    if (epoch != sessionEpoch)
                    {
                        return;
                    }

                    if (!result.Ok && result.Kind == CloudKind.SessionExpired && retryAfterRefresh &&
                        !string.IsNullOrEmpty(session?.RefreshToken))
                    {
                        UploadSnapshot(snapshot, retryAfterRefresh: false);
                        return;
                    }

                    uploadInFlight = false;
                    if (!result.Ok)
                    {
                        SetFeedback(CloudUserMessages.For(result.Kind));
                        if (result.Kind == CloudKind.SessionExpired)
                        {
                            Logout();
                        }

                        if (HasSession)
                        {
                            uploadQueued = true;
                        }
                        return;
                    }

                    if (result.Value != null)
                    {
                        accountStore.AdoptCloudTimestamp(result.Value.UpdatedAtUnixMs);
                        LastSyncLabel = FormatSync(result.Value.UpdatedAtUnixMs);
                    }

                    SetFeedback(LastFeedback);
                    TryDrainUpload();
                });
            }, forceRefresh: !retryAfterRefresh, failed: () =>
            {
                if (epoch != sessionEpoch)
                {
                    return;
                }

                uploadInFlight = false;
                if (HasSession)
                {
                    uploadQueued = true;
                }
            });
        }

        private void WithFreshToken(Action<string> then, bool forceRefresh = false, Action failed = null)
        {
            if (session == null)
            {
                failed?.Invoke();
                return;
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if ((!forceRefresh && session.AccessExpiresAtUnixMs - 30_000 > now) ||
                string.IsNullOrEmpty(session.RefreshToken))
            {
                then(session.AccessToken);
                return;
            }

            int epoch = sessionEpoch;
            backend.Refresh(session.RefreshToken, result =>
            {
                if (epoch != sessionEpoch)
                {
                    failed?.Invoke();
                    return;
                }

                if (!result.Ok)
                {
                    SetFeedback(CloudUserMessages.For(result.Kind));
                    if (result.Kind == CloudKind.SessionExpired || result.Kind == CloudKind.InvalidCredentials)
                    {
                        Logout();
                    }

                    failed?.Invoke();
                    return;
                }

                session = result.Value;
                CloudSessionStore.Save(session);
                then(session.AccessToken);
            });
        }

        private static string FormatSync(long unixMs)
        {
            if (unixMs <= 0)
            {
                return CloudUserMessages.NoCloudRow;
            }

            DateTimeOffset time = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime();
            return time.ToString("yyyy-MM-dd HH:mm");
        }

        private void SetFeedback(string message)
        {
            LastFeedback = message ?? string.Empty;
            onFeedback?.Invoke(LastFeedback);
        }

        private void OnDestroy()
        {
            if (accountStore != null)
            {
                accountStore.SavedForCloud -= NotifyLocalSave;
            }
        }
    }
}
