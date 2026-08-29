using UnityEngine;

namespace Multitask.Cloud
{
    [CreateAssetMenu(fileName = "SupabaseConfig", menuName = "Multitask/Supabase Config")]
    public sealed class SupabaseConfig : ScriptableObject
    {
        [Tooltip("Supabase project URL. Example: https://xxxx.supabase.co")]
        public string projectUrl;

        [Tooltip("anon public key. Do not commit a filled secrets asset.")]
        public string anonKey;

        public bool HasCredentials =>
            !string.IsNullOrWhiteSpace(projectUrl) && !string.IsNullOrWhiteSpace(anonKey);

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
