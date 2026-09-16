using System;
using Multitask.Progress;

namespace Multitask.Cloud
{
    public interface ICloudSaveBackend
    {
        bool IsConfigured { get; }

        void Login(string email, string password, Action<CloudResult<CloudAuthSession>> completed);

        void Refresh(string refreshToken, Action<CloudResult<CloudAuthSession>> completed);

        void GetSave(string accessToken, string gameId, Action<CloudResult<CloudSaveRecord>> completed);

        void UpsertSave(
            string accessToken,
            string gameId,
            PlayerAccountState saveData,
            Action<CloudResult<CloudSaveRecord>> completed);

        void Logout(string accessToken);
    }
}
