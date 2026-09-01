using UnityEngine;

namespace Multitask.Cloud
{
    public static class CloudSessionStore
    {
        public const string AccessKey = "multitask.cloud.access";
        public const string RefreshKey = "multitask.cloud.refresh";
        public const string EmailKey = "multitask.cloud.email";
        public const string ExpiresKey = "multitask.cloud.expires";
        public const string RememberSessionKey = "multitask.cloud.remember-session";

        public static bool RememberSession => PlayerPrefs.GetInt(RememberSessionKey, 0) != 0;

        public static void Save(CloudAuthSession session)
        {
            if (session == null || string.IsNullOrEmpty(session.AccessToken))
            {
                ForgetCredentials();
                PlayerPrefs.Save();
                return;
            }

            if (!RememberSession)
            {
                ForgetCredentials();
                PlayerPrefs.Save();
                return;
            }

            PlayerPrefs.SetString(AccessKey, session.AccessToken);
            PlayerPrefs.SetString(RefreshKey, session.RefreshToken ?? string.Empty);
            PlayerPrefs.SetString(EmailKey, session.Email ?? string.Empty);
            PlayerPrefs.SetString(ExpiresKey, session.AccessExpiresAtUnixMs.ToString());
            PlayerPrefs.Save();
        }

        public static CloudAuthSession Load()
        {
            if (!RememberSession)
            {
                ForgetCredentials();
                PlayerPrefs.Save();
                return null;
            }

            string access = PlayerPrefs.GetString(AccessKey, string.Empty);
            if (string.IsNullOrEmpty(access))
            {
                return null;
            }

            long.TryParse(PlayerPrefs.GetString(ExpiresKey, "0"), out long expires);
            return new CloudAuthSession
            {
                AccessToken = access,
                RefreshToken = PlayerPrefs.GetString(RefreshKey, string.Empty),
                Email = PlayerPrefs.GetString(EmailKey, string.Empty),
                AccessExpiresAtUnixMs = expires
            };
        }

        public static void Clear()
        {
            ForgetCredentials();
            PlayerPrefs.DeleteKey(RememberSessionKey);
            PlayerPrefs.Save();
        }

        public static void SetRememberSession(bool enabled)
        {
            PlayerPrefs.SetInt(RememberSessionKey, enabled ? 1 : 0);
            if (!enabled)
            {
                ForgetCredentials();
            }

            PlayerPrefs.Save();
        }

        private static void ForgetCredentials()
        {
            PlayerPrefs.DeleteKey(AccessKey);
            PlayerPrefs.DeleteKey(RefreshKey);
            PlayerPrefs.DeleteKey(EmailKey);
            PlayerPrefs.DeleteKey(ExpiresKey);
        }
    }
}
