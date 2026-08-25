using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Progress
{
    public sealed class PlayerAccountStore
    {
        public const string PlayerPrefsKey = "multitask.account.v1";

        private bool persistToPlayerPrefs;
        private string prefsKey = PlayerPrefsKey;

        public PlayerAccountState State { get; private set; } = PlayerAccountState.CreateDefault();

        public static PlayerAccountStore LoadPersistent(string key = PlayerPrefsKey)
        {
            var store = new PlayerAccountStore
            {
                persistToPlayerPrefs = true,
                prefsKey = string.IsNullOrWhiteSpace(key) ? PlayerPrefsKey : key
            };
            store.State = Parse(PlayerPrefs.GetString(store.prefsKey, string.Empty));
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
            Save();
        }

        public void RecordClear(int sourceId)
        {
            if (!IsKnown(sourceId))
            {
                return;
            }

            State.Get(sourceId).clears++;
            Save();
        }

        public void ReplaceState(PlayerAccountState state)
        {
            State = state ?? PlayerAccountState.CreateDefault();
            State.EnsureDifficultySlots();
            ActionKeyMap.Apply(State);
            Save();
        }

        public bool TryBindAction(bool rightShiftSlot, Key key, out string error)
        {
            if (!ActionKeyMap.TryAssign(rightShiftSlot, key, State, out error))
            {
                return false;
            }

            Save();
            return true;
        }

        public void Save()
        {
            if (!persistToPlayerPrefs)
            {
                return;
            }

            PlayerPrefs.SetString(prefsKey, ToJson());
            PlayerPrefs.Save();
        }

        private static bool IsKnown(int sourceId) =>
            sourceId >= 1 && sourceId <= PlayerAccountState.DifficultyCount;
    }
}
