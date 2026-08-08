using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Multitask.Data
{
    [CreateAssetMenu(fileName = "Minigame", menuName = "Multitask/Minigame Definition")]
    public sealed class MinigameDefinition : ScriptableObject
    {
        [SerializeField] private string id = "minigame";
        [SerializeField] private string displayName = "Minigame";
        [SerializeField] private string[] legacyTargetNames = System.Array.Empty<string>();
        [SerializeField] private GameObject prefab;
        [SerializeField] private InputActionReference startAction;

        public string Id => id;
        public string DisplayName => displayName;
        public IReadOnlyList<string> LegacyTargetNames => legacyTargetNames;
        public GameObject Prefab => prefab;
        public InputActionReference StartAction => startAction;

        public void Configure(string definitionId, string label, params string[] scratchTargetNames)
        {
            id = string.IsNullOrWhiteSpace(definitionId) ? name : definitionId.Trim();
            displayName = string.IsNullOrWhiteSpace(label) ? id : label.Trim();
            legacyTargetNames = scratchTargetNames ?? System.Array.Empty<string>();
        }

        public void SetPrefab(GameObject value)
        {
            prefab = value;
        }

        public void SetStartAction(InputActionReference value)
        {
            startAction = value;
        }
    }
}
