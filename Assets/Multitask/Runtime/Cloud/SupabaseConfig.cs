using UnityEngine;
using UnityEngine.Serialization;

namespace Multitask.Cloud
{
    [CreateAssetMenu(fileName = "SupabaseConfig", menuName = "Multitask/Supabase Config")]
    public sealed class SupabaseConfig : ScriptableObject
    {
        [Tooltip("Supabase project URL. Example: https://xxxx.supabase.co")]
        public string projectUrl;

        [Tooltip("Supabase publishable/public key. Do not commit a filled secrets asset.")]
        [FormerlySerializedAs("anonKey")]
        public string publicApiKey;

        public bool HasCredentials =>
            !string.IsNullOrWhiteSpace(projectUrl) && !string.IsNullOrWhiteSpace(publicApiKey);

        public string NormalizedUrl
        {
            get
            {
                if (string.IsNullOrWhiteSpace(projectUrl))
                {
                    return string.Empty;
                }

                return projectUrl.Trim().TrimEnd('/');
            }
        }
    }
}
