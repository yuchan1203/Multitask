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
    }

    /// <summary>
    /// Shared Phase 6 save payload. 6.2 persists play/clear counts; later slices fill keybinds and settings.
    /// </summary>
    [Serializable]
    public sealed class PlayerAccountState
    {
        public const int CurrentSchemaVersion = 1;
        public const int DifficultyCount = 6;

        public int v = CurrentSchemaVersion;
        public DifficultyCountRecord[] difficulties = Array.Empty<DifficultyCountRecord>();
        public string actionRightShift = "RightShift";
        public string actionSpace = "Space";
        public float effectsVolume = 0.65f;
        public bool effectsEnabled = true;
        public bool highContrast;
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
                difficulties[sourceId - 1] = row;
            }
        }

        public DifficultyCountRecord Get(int sourceId)
        {
            EnsureDifficultySlots();
            int clamped = Mathf.Clamp(sourceId, 1, DifficultyCount);
            return difficulties[clamped - 1];
        }
    }
}
