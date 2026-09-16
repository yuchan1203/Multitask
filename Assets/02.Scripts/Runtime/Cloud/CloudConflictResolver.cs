using System;
using System.Globalization;
using Multitask.Progress;

namespace Multitask.Cloud
{
    public static class CloudConflictResolver
    {
        public const long TieWindowMs = 1000;

        public static CloudConflictDecision Resolve(PlayerAccountState local, CloudSaveRecord cloud)
        {
            PlayerAccountState localState = local ?? PlayerAccountState.CreateDefault();
            localState.EnsureDifficultySlots();
            bool localDefault = localState.IsCloudDefault();

            if (cloud == null || cloud.SaveData == null)
            {
                return localDefault
                    ? new CloudConflictDecision(CloudConflictAction.NoOp)
                    : new CloudConflictDecision(CloudConflictAction.UploadLocal);
            }

            if (localDefault)
            {
                return new CloudConflictDecision(CloudConflictAction.ApplyCloud, cloud);
            }

            long localMs = localState.clientUpdatedAt;
            long cloudMs = cloud.UpdatedAtUnixMs;
            long delta = localMs - cloudMs;
            if (Math.Abs(delta) <= TieWindowMs)
            {
                return new CloudConflictDecision(CloudConflictAction.NoOp, cloud);
            }

            return delta > 0
                ? new CloudConflictDecision(CloudConflictAction.UploadLocal, cloud)
                : new CloudConflictDecision(CloudConflictAction.ApplyCloud, cloud);
        }

        public static bool TryParseUtcMs(string iso, out long unixMs)
        {
            unixMs = 0;
            if (string.IsNullOrWhiteSpace(iso))
            {
                return false;
            }

            if (DateTimeOffset.TryParse(
                    iso.Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTimeOffset parsed))
            {
                unixMs = parsed.ToUnixTimeMilliseconds();
                return true;
            }

            return false;
        }
    }
}
