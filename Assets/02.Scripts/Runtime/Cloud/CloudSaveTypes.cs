using System;
using Multitask.Progress;

namespace Multitask.Cloud
{
    public static class CloudGameIds
    {
        public const string Multitask1 = "multitask_1";
    }

    public enum CloudKind
    {
        Ok,
        InvalidCredentials,
        Network,
        Timeout,
        SessionExpired,
        Server,
        NotConfigured,
        Parse,
        UnsupportedVersion
    }

    public readonly struct CloudResult<T>
    {
        public CloudResult(CloudKind kind, T value = default, string detail = null)
        {
            Kind = kind;
            Value = value;
            Detail = detail;
        }

        public CloudKind Kind { get; }
        public T Value { get; }
        public string Detail { get; }
        public bool Ok => Kind == CloudKind.Ok;

        public static CloudResult<T> Success(T value) => new(CloudKind.Ok, value);

        public static CloudResult<T> Fail(CloudKind kind, string detail = null) =>
            new(kind, default, detail);
    }

    [Serializable]
    public sealed class CloudAuthSession
    {
        public string AccessToken;
        public string RefreshToken;
        public string Email;
        public long AccessExpiresAtUnixMs;
    }

    public sealed class CloudSaveRecord
    {
        public PlayerAccountState SaveData;
        public long UpdatedAtUnixMs;
        public string UpdatedAtRaw;
    }

    public enum CloudConflictAction
    {
        NoOp,
        UploadLocal,
        ApplyCloud
    }

    public readonly struct CloudConflictDecision
    {
        public CloudConflictDecision(CloudConflictAction action, CloudSaveRecord cloud = null)
        {
            Action = action;
            Cloud = cloud;
        }

        public CloudConflictAction Action { get; }
        public CloudSaveRecord Cloud { get; }
    }
}
