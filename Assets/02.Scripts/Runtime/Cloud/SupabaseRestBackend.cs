using System;
using System.Collections;
using System.Text;
using Multitask.Progress;
using UnityEngine;
using UnityEngine.Networking;

namespace Multitask.Cloud
{
    public sealed class SupabaseRestBackend : ICloudSaveBackend
    {
        private const int TimeoutSeconds = 15;
        private readonly MonoBehaviour host;
        private readonly SupabaseConfig config;

        public SupabaseRestBackend(MonoBehaviour host, SupabaseConfig config)
        {
            this.host = host;
            this.config = config;
        }

        public bool IsConfigured => config != null && config.HasCredentials && host != null;

        public void Login(string email, string password, Action<CloudResult<CloudAuthSession>> completed)
        {
            if (!EnsureConfigured(completed))
            {
                return;
            }

            string body = JsonUtility.ToJson(new PasswordGrant
            {
                email = email ?? string.Empty,
                password = password ?? string.Empty
            });
            host.StartCoroutine(PostAuth("token?grant_type=password", body, completed));
        }

        public void Refresh(string refreshToken, Action<CloudResult<CloudAuthSession>> completed)
        {
            if (!EnsureConfigured(completed))
            {
                return;
            }

            string body = JsonUtility.ToJson(new RefreshGrant { refresh_token = refreshToken ?? string.Empty });
            host.StartCoroutine(PostAuth("token?grant_type=refresh_token", body, completed));
        }

        public void GetSave(string accessToken, string gameId, Action<CloudResult<CloudSaveRecord>> completed)
        {
            if (!EnsureConfigured(completed))
            {
                return;
            }

            string url = $"{config.NormalizedUrl}/rest/v1/game_saves?select=save_data,updated_at&game_id=eq.{UnityWebRequest.EscapeURL(gameId)}&limit=1";
            host.StartCoroutine(Send(url, "GET", accessToken, null, false, raw => ParseGet(raw, completed)));
        }

        public void UpsertSave(
            string accessToken,
            string gameId,
            PlayerAccountState saveData,
            Action<CloudResult<CloudSaveRecord>> completed)
        {
            if (!EnsureConfigured(completed))
            {
                return;
            }

            string body = JsonUtility.ToJson(new UpsertBody
            {
                game_id = gameId,
                save_data = saveData
            });
            string url =
                $"{config.NormalizedUrl}/rest/v1/game_saves?on_conflict=user_id,game_id";
            host.StartCoroutine(Send(url, "POST", accessToken, body, true, raw => ParseGet(raw, completed)));
        }

        public void Logout(string accessToken)
        {
            if (!IsConfigured || string.IsNullOrEmpty(accessToken))
            {
                return;
            }

            host.StartCoroutine(PostLogout(accessToken));
        }

        private bool EnsureConfigured<T>(Action<CloudResult<T>> completed)
        {
            if (IsConfigured)
            {
                return true;
            }

            completed?.Invoke(CloudResult<T>.Fail(CloudKind.NotConfigured));
            return false;
        }

        private IEnumerator PostAuth(string path, string body, Action<CloudResult<CloudAuthSession>> completed)
        {
            yield return Send(
                $"{config.NormalizedUrl}/auth/v1/{path}",
                "POST",
                null,
                body,
                false,
                raw =>
                {
                    if (raw.Kind != CloudKind.Ok)
                    {
                        completed(CloudResult<CloudAuthSession>.Fail(raw.Kind, raw.Detail));
                        return;
                    }

                    completed(ParseAuth(raw.Value, raw.Kind));
                },
                treat400AsCredentials: true);
        }

        private IEnumerator PostLogout(string accessToken)
        {
            yield return Send(
                $"{config.NormalizedUrl}/auth/v1/logout",
                "POST",
                accessToken,
                "{}",
                false,
                _ => { });
        }

        private IEnumerator Send(
            string url,
            string method,
            string bearer,
            string body,
            bool upsertPrefer,
            Action<CloudResult<string>> completed,
            bool treat400AsCredentials = false)
        {
            using UnityWebRequest request = new(url, method);
            if (!string.IsNullOrEmpty(body))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            }

            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = TimeoutSeconds;
            request.SetRequestHeader("apikey", config.publicApiKey);
            if (!string.IsNullOrEmpty(bearer))
            {
                request.SetRequestHeader("Authorization", "Bearer " + bearer);
            }
            request.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrEmpty(body))
            {
                request.SetRequestHeader("Content-Type", "application/json");
            }

            if (upsertPrefer)
            {
                request.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=representation");
            }

            yield return request.SendWebRequest();
            completed(Classify(request, treat400AsCredentials));
        }

        private static CloudResult<string> Classify(UnityWebRequest request, bool treat400AsCredentials)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError)
            {
                LogWebGlFailure(request, request.responseCode);
                bool timeout = request.error != null &&
                               request.error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0;
                return CloudResult<string>.Fail(timeout ? CloudKind.Timeout : CloudKind.Network, request.error);
            }

            long code = request.responseCode;
            string text = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
            if (request.result == UnityWebRequest.Result.Success && code >= 200 && code < 300)
            {
                return CloudResult<string>.Success(text ?? string.Empty);
            }

            LogWebGlFailure(request, code);

            if (treat400AsCredentials && (code == 400 || code == 401))
            {
                return CloudResult<string>.Fail(CloudKind.InvalidCredentials, text);
            }

            if (code == 401)
            {
                return CloudResult<string>.Fail(CloudKind.SessionExpired, text);
            }

            if (code >= 500)
            {
                return CloudResult<string>.Fail(CloudKind.Server, text);
            }

            if (request.result == UnityWebRequest.Result.ProtocolError)
            {
                return CloudResult<string>.Fail(CloudKind.Network, text);
            }

            return CloudResult<string>.Fail(CloudKind.Network, request.error);
        }

        private static void LogWebGlFailure(UnityWebRequest request, long statusCode)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string origin = "unknown";
            if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out Uri page))
            {
                origin = page.GetLeftPart(UriPartial.Authority);
            }

            // Never log request headers or response bodies: they may contain credentials or tokens.
            Debug.LogWarning($"[Multitask.Cloud] WebGL request failed: method={request.method}, status={statusCode}, origin={origin}");
#endif
        }

        private static CloudResult<CloudAuthSession> ParseAuth(string json, CloudKind fallback)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return CloudResult<CloudAuthSession>.Fail(CloudKind.Parse);
            }

            AuthResponse parsed;
            try
            {
                parsed = JsonUtility.FromJson<AuthResponse>(json);
            }
            catch (ArgumentException)
            {
                return CloudResult<CloudAuthSession>.Fail(CloudKind.Parse);
            }

            if (parsed == null || string.IsNullOrEmpty(parsed.access_token))
            {
                return CloudResult<CloudAuthSession>.Fail(
                    fallback == CloudKind.Ok ? CloudKind.InvalidCredentials : fallback,
                    json);
            }

            long expires = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() +
                           Math.Max(1, parsed.expires_in) * 1000L;
            return CloudResult<CloudAuthSession>.Success(new CloudAuthSession
            {
                AccessToken = parsed.access_token,
                RefreshToken = parsed.refresh_token,
                Email = parsed.user != null ? parsed.user.email : string.Empty,
                AccessExpiresAtUnixMs = expires
            });
        }

        private static void ParseGet(CloudResult<string> raw, Action<CloudResult<CloudSaveRecord>> completed)
        {
            if (raw.Kind != CloudKind.Ok)
            {
                completed(CloudResult<CloudSaveRecord>.Fail(raw.Kind, raw.Detail));
                return;
            }

            string text = string.IsNullOrWhiteSpace(raw.Value) ? "[]" : raw.Value.Trim();
            if (text == "[]")
            {
                completed(CloudResult<CloudSaveRecord>.Success(null));
                return;
            }

            GameSaveRowList wrapped;
            try
            {
                wrapped = JsonUtility.FromJson<GameSaveRowList>("{\"rows\":" + text + "}");
            }
            catch (ArgumentException)
            {
                completed(CloudResult<CloudSaveRecord>.Fail(CloudKind.Parse, text));
                return;
            }

            if (wrapped == null || wrapped.rows == null || wrapped.rows.Length == 0)
            {
                completed(CloudResult<CloudSaveRecord>.Success(null));
                return;
            }

            GameSaveRow row = wrapped.rows[0];
            if (row == null || row.save_data == null)
            {
                completed(CloudResult<CloudSaveRecord>.Success(null));
                return;
            }

            if (row.save_data.v < 1 || row.save_data.v > PlayerAccountState.CurrentSchemaVersion)
            {
                completed(CloudResult<CloudSaveRecord>.Fail(CloudKind.UnsupportedVersion, row.save_data.v.ToString()));
                return;
            }

            row.save_data.EnsureDifficultySlots();
            if (!CloudConflictResolver.TryParseUtcMs(row.updated_at, out long ms))
            {
                completed(CloudResult<CloudSaveRecord>.Fail(CloudKind.Parse, row.updated_at));
                return;
            }
            completed(CloudResult<CloudSaveRecord>.Success(new CloudSaveRecord
            {
                SaveData = row.save_data,
                UpdatedAtUnixMs = ms,
                UpdatedAtRaw = row.updated_at
            }));
        }

        [Serializable]
        private sealed class PasswordGrant
        {
            public string email;
            public string password;
        }

        [Serializable]
        private sealed class RefreshGrant
        {
            public string refresh_token;
        }

        [Serializable]
        private sealed class AuthResponse
        {
            public string access_token;
            public string refresh_token;
            public int expires_in = 3600;
            public AuthUser user;
        }

        [Serializable]
        private sealed class AuthUser
        {
            public string email;
        }

        [Serializable]
        private sealed class UpsertBody
        {
            public string game_id;
            public PlayerAccountState save_data;
        }

        [Serializable]
        private sealed class GameSaveRow
        {
            public string updated_at;
            public PlayerAccountState save_data;
        }

        [Serializable]
        private sealed class GameSaveRowList
        {
            public GameSaveRow[] rows;
        }
    }
}
