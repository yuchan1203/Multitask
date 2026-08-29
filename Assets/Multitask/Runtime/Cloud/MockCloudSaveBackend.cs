using System;
using Multitask.Progress;

namespace Multitask.Cloud
{
    public sealed class MockCloudSaveBackend : ICloudSaveBackend
    {
        public bool IsConfigured { get; set; } = true;
        public string ExpectedEmail = "test@example.com";
        public string ExpectedPassword = "password";
        public CloudAuthSession Session;
        public CloudSaveRecord Stored;
        public int LoginCount;
        public int GetCount;
        public int UpsertCount;
        public int LogoutCount;
        public int RefreshCount;
        public CloudKind NextFailure = CloudKind.Ok;

        public void Login(string email, string password, Action<CloudResult<CloudAuthSession>> completed)
        {
            LoginCount++;
            if (Fail(completed))
            {
                return;
            }

            if (!string.Equals(email, ExpectedEmail, StringComparison.Ordinal) ||
                !string.Equals(password, ExpectedPassword, StringComparison.Ordinal))
            {
                completed(CloudResult<CloudAuthSession>.Fail(CloudKind.InvalidCredentials));
                return;
            }

            Session = new CloudAuthSession
            {
                AccessToken = "mock-access",
                RefreshToken = "mock-refresh",
                Email = email,
                AccessExpiresAtUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 3_600_000
            };
            completed(CloudResult<CloudAuthSession>.Success(Session));
        }

        public void Refresh(string refreshToken, Action<CloudResult<CloudAuthSession>> completed)
        {
            RefreshCount++;
            if (Fail(completed))
            {
                return;
            }

            if (Session == null || Session.RefreshToken != refreshToken)
            {
                completed(CloudResult<CloudAuthSession>.Fail(CloudKind.SessionExpired));
                return;
            }

            completed(CloudResult<CloudAuthSession>.Success(Session));
        }

        public void GetSave(string accessToken, string gameId, Action<CloudResult<CloudSaveRecord>> completed)
        {
            GetCount++;
            if (Fail(completed))
            {
                return;
            }

            completed(CloudResult<CloudSaveRecord>.Success(Stored));
        }

        public void UpsertSave(
            string accessToken,
            string gameId,
            PlayerAccountState saveData,
            Action<CloudResult<CloudSaveRecord>> completed)
        {
            UpsertCount++;
            if (Fail(completed))
            {
                return;
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Stored = new CloudSaveRecord
            {
                SaveData = saveData,
                UpdatedAtUnixMs = now,
                UpdatedAtRaw = DateTimeOffset.FromUnixTimeMilliseconds(now).ToString("o")
            };
            completed(CloudResult<CloudSaveRecord>.Success(Stored));
        }

        public void Logout(string accessToken)
        {
            LogoutCount++;
            Session = null;
        }

        private bool Fail<T>(Action<CloudResult<T>> completed)
        {
            if (NextFailure == CloudKind.Ok)
            {
                return false;
            }

            completed(CloudResult<T>.Fail(NextFailure));
            NextFailure = CloudKind.Ok;
            return true;
        }
    }
}
