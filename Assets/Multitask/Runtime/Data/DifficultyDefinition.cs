using UnityEngine;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "Difficulty", menuName = "Multitask/Difficulty Definition")]
    public sealed class DifficultyDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int sourceId = 1;
        [SerializeField] private string displayName = "보통";
        [SerializeField, Min(1f)] private float startingHealth = 60f;
        [SerializeField, Min(1f)] private float fullRunSeconds = 60f;
        [SerializeField] private bool hidden;
        [SerializeField] private string legacyUnlockCode = string.Empty;

        public int SourceId => sourceId;
        public string DisplayName => displayName;
        public float StartingHealth => startingHealth;
        public float FullRunSeconds => fullRunSeconds;
        public bool Hidden => hidden;
        public string LegacyUnlockCode => legacyUnlockCode;

        public void Configure(int id, string label, float health, float seconds, bool isHidden = false, string unlockCode = "")
        {
            sourceId = Mathf.Max(1, id);
            displayName = string.IsNullOrWhiteSpace(label) ? $"Difficulty {sourceId}" : label.Trim();
            startingHealth = Mathf.Max(1f, health);
            fullRunSeconds = Mathf.Max(1f, seconds);
            hidden = isHidden;
            legacyUnlockCode = unlockCode ?? string.Empty;
        }

        private void OnValidate()
        {
            sourceId = Mathf.Max(1, sourceId);
            startingHealth = Mathf.Max(1f, startingHealth);
            fullRunSeconds = Mathf.Max(1f, fullRunSeconds);
        }
    }
}
