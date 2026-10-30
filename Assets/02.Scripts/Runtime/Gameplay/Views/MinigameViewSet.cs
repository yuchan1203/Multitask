using System;
using Multitask.Data;
using UnityEngine;

namespace Multitask.Gameplay
{
    /// <summary>Which view prefab each minigame family uses. A family without a prefab is built from code.</summary>
    [CreateAssetMenu(fileName = "MinigameViews", menuName = "Multitask/Minigame View Set")]
    public sealed class MinigameViewSet : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public MinigameModuleKind Kind;
            public MinigameViewLayout Prefab;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public int Count => entries?.Length ?? 0;

        public MinigameViewLayout PrefabFor(MinigameModuleKind kind)
        {
            if (entries == null)
            {
                return null;
            }

            foreach (Entry entry in entries)
            {
                if (entry != null && entry.Kind == kind && entry.Prefab != null)
                {
                    return entry.Prefab;
                }
            }

            return null;
        }

        public void SetEntries(Entry[] value)
        {
            entries = value ?? Array.Empty<Entry>();
        }
    }
}
