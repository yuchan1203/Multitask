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
        [SerializeField] private string familyId = "minigame";
        [SerializeField] private MinigameModuleKind moduleKind;
        [SerializeField] private MinigameControlScheme controlScheme;
        [SerializeField, Range(0, 64)] private int legacyId;
        [SerializeField, TextArea] private string controlHint = string.Empty;

        public string Id => id;
        public string DisplayName => displayName;
        public IReadOnlyList<string> LegacyTargetNames => legacyTargetNames;
        public string FamilyId => string.IsNullOrWhiteSpace(familyId) ? id : familyId;
        public MinigameModuleKind ModuleKind => moduleKind;
        public MinigameControlScheme ControlScheme => controlScheme;
        public int LegacyId => legacyId;
        public InputChannel InputChannels => MinigameControlUtility.Channels(controlScheme);
        public string ControlHint => string.IsNullOrWhiteSpace(controlHint) ? MinigameControlUtility.DefaultHint(controlScheme) : controlHint;
        public bool IsPlayableVariant => moduleKind != MinigameModuleKind.Unknown && legacyId is >= 1 and <= 64 && InputChannels != InputChannel.None;
        public Key StartKey => MinigameControlUtility.StartKey(controlScheme);

        public void Configure(string definitionId, string label, params string[] scratchTargetNames)
        {
            id = string.IsNullOrWhiteSpace(definitionId) ? name : definitionId.Trim();
            displayName = string.IsNullOrWhiteSpace(label) ? id : label.Trim();
            legacyTargetNames = scratchTargetNames ?? System.Array.Empty<string>();
            if (string.IsNullOrWhiteSpace(familyId) || familyId == "minigame")
            {
                familyId = id;
            }
        }

        public void ConfigureLegacyVariant(
            string definitionId,
            string label,
            string family,
            MinigameModuleKind kind,
            MinigameControlScheme controls,
            int originalLegacyId,
            string hint,
            params string[] scratchTargetNames)
        {
            Configure(definitionId, label, scratchTargetNames);
            familyId = string.IsNullOrWhiteSpace(family) ? Id : family.Trim();
            moduleKind = kind;
            controlScheme = controls;
            legacyId = Mathf.Clamp(originalLegacyId, 1, 64);
            controlHint = hint ?? string.Empty;
        }
    }
}
