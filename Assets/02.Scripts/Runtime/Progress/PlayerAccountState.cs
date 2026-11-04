using System;
using UnityEngine;

namespace Multitask.Progress
{
    [Serializable]
    public sealed class DifficultyCountRecord
    {
        public int sourceId;
        public int plays;
        public int clears;
        // Longest time survived in one run (all stages summed). Older saves omit it and read as 0.
        public float bestSeconds;
        // Most health left at the end of a cleared run (how little was lost). Older saves omit it and read as 0 = none.
        public float bestClearHealth;
    }

    /// <summary>
    /// Shared save payload: play/clear counts, action keys, and settings snapshot.
    /// </summary>
    [Serializable]
    public sealed class PlayerAccountState
    {
        public const int CurrentSchemaVersion = 1;
        public const int DifficultyCount = 6;

        public const float DefaultEffectsVolume = 0.65f;
        public const float DefaultMusicVolume = 0.65f;
        public const string DefaultRightShiftKey = "Numpad0";
        public const string DefaultSpaceKey = "Space";

        public int v = CurrentSchemaVersion;
        public long clientUpdatedAt;
        public DifficultyCountRecord[] difficulties = Array.Empty<DifficultyCountRecord>();
        public string actionRightShift = DefaultRightShiftKey;
        public string actionSpace = DefaultSpaceKey;
        public float effectsVolume = DefaultEffectsVolume;
        public bool effectsEnabled = true;
        // Added after the first release; older saves and MT6- codes lack it and read as the default.
        public float musicVolume = DefaultMusicVolume;
        public bool fullscreen;
        public int resolutionIndex = 1;

        public static PlayerAccountState CreateDefault()
        {
            var state = new PlayerAccountState();
            state.EnsureDifficultySlots();
            return state;
        }

        public void EnsureDifficultySlots()
        {
            var byId = new DifficultyCountRecord[DifficultyCount];
            if (difficulties != null)
            {
                for (int index = 0; index < difficulties.Length; index++)
                {
                    DifficultyCountRecord row = difficulties[index];
                    if (row == null || row.sourceId < 1 || row.sourceId > DifficultyCount)
                    {
                        continue;
                    }

                    byId[row.sourceId - 1] = row;
                }
            }

            difficulties = new DifficultyCountRecord[DifficultyCount];
            for (int sourceId = 1; sourceId <= DifficultyCount; sourceId++)
            {
                DifficultyCountRecord row = byId[sourceId - 1] ?? new DifficultyCountRecord { sourceId = sourceId };
                row.sourceId = sourceId;
                row.plays = Mathf.Max(0, row.plays);
                row.clears = Mathf.Max(0, row.clears);
                row.bestSeconds = float.IsNaN(row.bestSeconds) || float.IsInfinity(row.bestSeconds)
                    ? 0f
                    : Mathf.Max(0f, row.bestSeconds);
                row.bestClearHealth = float.IsNaN(row.bestClearHealth) || float.IsInfinity(row.bestClearHealth)
                    ? 0f
                    : Mathf.Max(0f, row.bestClearHealth);
                difficulties[sourceId - 1] = row;
            }
        }

        public DifficultyCountRecord Get(int sourceId)
        {
            EnsureDifficultySlots();
            int clamped = Mathf.Clamp(sourceId, 1, DifficultyCount);
            return difficulties[clamped - 1];
        }

        /// <summary>
        /// 클라우드 newer-wins용 기본값. 화면 필드(fullscreen/resolutionIndex)는 넣지 않는다.
        /// </summary>
        public bool IsCloudDefault()
        {
            EnsureDifficultySlots();
            if (clientUpdatedAt != 0)
            {
                return false;
            }

            for (int index = 0; index < difficulties.Length; index++)
            {
                DifficultyCountRecord row = difficulties[index];
                if (row != null && (row.plays != 0 || row.clears != 0 || row.bestSeconds > 0f || row.bestClearHealth > 0f))
                {
                    return false;
                }
            }

            if (!string.Equals(actionRightShift, DefaultRightShiftKey, StringComparison.Ordinal) ||
                !string.Equals(actionSpace, DefaultSpaceKey, StringComparison.Ordinal))
            {
                return false;
            }

            if (Mathf.Abs(effectsVolume - DefaultEffectsVolume) > 0.001f || !effectsEnabled ||
                Mathf.Abs(musicVolume - DefaultMusicVolume) > 0.001f)
            {
                return false;
            }

            return true;
        }
    }
}
