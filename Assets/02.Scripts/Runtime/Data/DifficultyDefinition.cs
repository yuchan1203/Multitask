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

        [Header("속도 곡선 (1 = 원본 속도)")]
        [Tooltip("운석·장애물·음식·표적이 움직이는 속도와 연타 게이지가 줄어드는 속도에 곱한다. 1.2면 20% 빨라진다.")]
        [SerializeField, Range(MinimumMultiplier, MaximumMultiplier)] private float objectSpeedMultiplier = 1f;
        [Tooltip("오브젝트 생성 간격과 들어가기 목표 주기에 곱한다. 0.8이면 20% 더 자주 나온다.")]
        [SerializeField, Range(MinimumMultiplier, MaximumMultiplier)] private float spawnIntervalMultiplier = 1f;

        public const float MinimumMultiplier = 0.25f;
        public const float MaximumMultiplier = 4f;

        public int SourceId => sourceId;
        public string DisplayName => displayName;
        public float StartingHealth => startingHealth;
        public float FullRunSeconds => fullRunSeconds;
        public bool Hidden => hidden;
        public string LegacyUnlockCode => legacyUnlockCode;
        public float ObjectSpeedMultiplier => objectSpeedMultiplier;
        public float SpawnIntervalMultiplier => spawnIntervalMultiplier;

        public void ConfigurePace(float objectSpeed, float spawnInterval)
        {
            objectSpeedMultiplier = Mathf.Clamp(objectSpeed, MinimumMultiplier, MaximumMultiplier);
            spawnIntervalMultiplier = Mathf.Clamp(spawnInterval, MinimumMultiplier, MaximumMultiplier);
        }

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
            objectSpeedMultiplier = Mathf.Clamp(objectSpeedMultiplier, MinimumMultiplier, MaximumMultiplier);
            spawnIntervalMultiplier = Mathf.Clamp(spawnIntervalMultiplier, MinimumMultiplier, MaximumMultiplier);
        }
    }
}
