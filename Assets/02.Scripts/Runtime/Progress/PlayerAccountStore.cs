using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Progress
{
    public enum AccountSaveKind
    {
        LocalOnly,
        StampAndUpload
    }

    public sealed class PlayerAccountStore
    {
        public const string PlayerPrefsKey = "multitask.account.v1";

        private static readonly Func<long> DefaultClock =
            () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public static Func<long> ClockMs = DefaultClock;

        private bool persistToPlayerPrefs;
        private string prefsKey = PlayerPrefsKey;

        public PlayerAccountState State { get; private set; } = PlayerAccountState.CreateDefault();

        public event Action SavedForCloud;

        public static void ResetClockForTests()
        {
            ClockMs = DefaultClock;
        }

        public static PlayerAccountStore LoadPersistent(string key = PlayerPrefsKey)
        {
            var store = new PlayerAccountStore
            {
                persistToPlayerPrefs = true,
                prefsKey = string.IsNullOrWhiteSpace(key) ? PlayerPrefsKey : key
            };
            string raw = PlayerPrefs.GetString(store.prefsKey, string.Empty);
            store.State = Parse(raw);
            store.MigrateClientTimestampIfNeeded(!string.IsNullOrWhiteSpace(raw));
            ActionKeyMap.Apply(store.State);
            return store;
        }

        public static PlayerAccountStore CreateIsolated()
        {
            var store = new PlayerAccountStore
            {
                persistToPlayerPrefs = false,
                State = PlayerAccountState.CreateDefault()
            };
            ActionKeyMap.Apply(store.State);
            return store;
        }

        public void IsolateInMemory()
        {
            persistToPlayerPrefs = false;
            State = PlayerAccountState.CreateDefault();
            ActionKeyMap.Apply(State);
        }

        public static PlayerAccountState Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return PlayerAccountState.CreateDefault();
            }

            PlayerAccountState state;
            try
            {
                state = JsonUtility.FromJson<PlayerAccountState>(json);
            }
            catch (ArgumentException)
            {
                return PlayerAccountState.CreateDefault();
            }

            if (state == null || state.v < 1 || state.v > PlayerAccountState.CurrentSchemaVersion)
            {
                return PlayerAccountState.CreateDefault();
            }

            state.EnsureDifficultySlots();
            return state;
        }

        public string ToJson()
        {
            State.EnsureDifficultySlots();
            return JsonUtility.ToJson(State);
        }

        public int Plays(int sourceId) => IsKnown(sourceId) ? State.Get(sourceId).plays : 0;

        public int Clears(int sourceId) => IsKnown(sourceId) ? State.Get(sourceId).clears : 0;

        public float BestSeconds(int sourceId) => IsKnown(sourceId) ? State.Get(sourceId).bestSeconds : 0f;

        /// <summary>Most health left at the end of a cleared run on this difficulty; 0 when never cleared (or cleared before this was recorded).</summary>
        public float BestClearHealth(int sourceId) => IsKnown(sourceId) ? State.Get(sourceId).bestClearHealth : 0f;

        /// <summary>Stores <paramref name="survivedSeconds"/> if it beats the difficulty's best. Returns true on a new best.</summary>
        public bool RecordSurvival(int sourceId, float survivedSeconds)
        {
            if (!IsKnown(sourceId) || float.IsNaN(survivedSeconds) || survivedSeconds <= State.Get(sourceId).bestSeconds)
            {
                return false;
            }

            State.Get(sourceId).bestSeconds = survivedSeconds;
            Save(AccountSaveKind.StampAndUpload);
            return true;
        }

        public bool IsUnlocked(int sourceId)
        {
            if (sourceId <= 1)
            {
                return true;
            }

            return IsKnown(sourceId) && Clears(sourceId - 1) >= 1;
        }

        public void RecordPlay(int sourceId)
        {
            if (!IsKnown(sourceId))
            {
                return;
            }

            State.Get(sourceId).plays++;
            Save(AccountSaveKind.StampAndUpload);
        }

        /// <summary>Counts a clear and keeps the most health left at the end of a clear.</summary>
        public void RecordClear(int sourceId, float remainingHealth = 0f)
        {
            if (!IsKnown(sourceId))
            {
                return;
            }

            DifficultyCountRecord row = State.Get(sourceId);
            row.clears++;
            if (!float.IsNaN(remainingHealth) && remainingHealth > row.bestClearHealth)
            {
                row.bestClearHealth = remainingHealth;
            }

            Save(AccountSaveKind.StampAndUpload);
        }

        public void ReplaceState(PlayerAccountState state, AccountSaveKind kind = AccountSaveKind.StampAndUpload)
        {
            State = state ?? PlayerAccountState.CreateDefault();
            State.EnsureDifficultySlots();
            ActionKeyMap.Apply(State);
            Save(kind);
        }

        public bool TryBindAction(bool rightShiftSlot, Key key, out string error)
        {
            string previous = rightShiftSlot ? State.actionRightShift : State.actionSpace;
            if (!ActionKeyMap.TryAssign(rightShiftSlot, key, State, out error))
            {
                return false;
            }

            string current = rightShiftSlot ? State.actionRightShift : State.actionSpace;
            if (string.Equals(previous, current, StringComparison.Ordinal))
            {
                return true;
            }

            Save(AccountSaveKind.StampAndUpload);
            return true;
        }

        public void Save(AccountSaveKind kind = AccountSaveKind.LocalOnly)
        {
            if (kind == AccountSaveKind.StampAndUpload)
            {
                State.clientUpdatedAt = ClockMs();
            }

            if (persistToPlayerPrefs)
            {
                PlayerPrefs.SetString(prefsKey, ToJson());
                PlayerPrefs.Save();
            }

            if (kind == AccountSaveKind.StampAndUpload)
            {
                SavedForCloud?.Invoke();
            }
        }

        public void AdoptCloudTimestamp(long updatedAtUnixMs)
        {
            State.clientUpdatedAt = Math.Max(0L, updatedAtUnixMs);
            Save(AccountSaveKind.LocalOnly);
        }

        private void MigrateClientTimestampIfNeeded(bool hadExistingJson)
        {
            if (!hadExistingJson || State.clientUpdatedAt != 0 || State.IsCloudDefault())
            {
                return;
            }

            State.clientUpdatedAt = ClockMs();
            Save(AccountSaveKind.LocalOnly);
        }

        private static bool IsKnown(int sourceId) =>
            sourceId >= 1 && sourceId <= PlayerAccountState.DifficultyCount;
    }
}
