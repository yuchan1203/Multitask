using System.Collections.Generic;
using System.Linq;
using Multitask.Data;
using Multitask.Progress;

namespace Multitask.UI
{
    public readonly struct PracticeOption
    {
        public PracticeOption(string label, MinigameDefinition variant)
        {
            Label = label;
            Variant = variant;
        }

        public string Label { get; }

        /// <summary>Null means "pick any variant of the family each time practice starts".</summary>
        public MinigameDefinition Variant { get; }

        public bool IsRandom => Variant == null;
    }

    /// <summary>
    /// The three practice choices for one family: random, the left-hand variant (A/D, WASD or action A)
    /// and the right-hand variant (arrow keys or action B).
    /// </summary>
    public static class PracticeOptions
    {
        public const int Count = 3;
        public const float StartingHealth = 100f;
        public const float DamagePerHit = 1f;

        /// <summary>Damage-flash slot id for the practice board; session slots use 0..3.</summary>
        public const int SlotIndex = 4;

        public static PracticeOption[] For(IReadOnlyList<MinigameDefinition> familyVariants)
        {
            MinigameDefinition[] variants = (familyVariants ?? new List<MinigameDefinition>())
                .Where(variant => variant != null && variant.IsPlayableVariant)
                .OrderBy(variant => variant.LegacyId)
                .ToArray();
            MinigameDefinition left = FirstOf(variants,
                MinigameControlScheme.WasdHorizontal, MinigameControlScheme.WasdTwoAxis, MinigameControlScheme.RightShiftAction,
                MinigameControlScheme.WasdVertical);
            MinigameDefinition right = FirstOf(variants,
                MinigameControlScheme.ArrowHorizontal, MinigameControlScheme.ArrowTwoAxis, MinigameControlScheme.SpaceAction,
                MinigameControlScheme.ArrowVertical);
            return new[]
            {
                new PracticeOption("랜덤", null),
                new PracticeOption(LabelFor(left), left),
                new PracticeOption(LabelFor(right), right)
            };
        }

        public static string LabelFor(MinigameDefinition variant)
        {
            if (variant == null)
            {
                return "-";
            }

            return variant.ControlScheme switch
            {
                MinigameControlScheme.WasdHorizontal => "A / D",
                MinigameControlScheme.WasdVertical => "W / S",
                MinigameControlScheme.WasdTwoAxis => "W A S D",
                MinigameControlScheme.ArrowHorizontal or MinigameControlScheme.ArrowVertical or MinigameControlScheme.ArrowTwoAxis => "방향키",
                MinigameControlScheme.RightShiftAction => "동작 A | " + ActionKeyMap.DisplayName(ActionKeyMap.RightShiftKey),
                MinigameControlScheme.SpaceAction => "동작 B | " + ActionKeyMap.DisplayName(ActionKeyMap.SpaceKey),
                _ => "-"
            };
        }

        public static MinigameDefinition Resolve(PracticeOption option, IReadOnlyList<MinigameDefinition> familyVariants, System.Random random)
        {
            if (!option.IsRandom)
            {
                return option.Variant;
            }

            MinigameDefinition[] variants = (familyVariants ?? new List<MinigameDefinition>())
                .Where(variant => variant != null && variant.IsPlayableVariant)
                .OrderBy(variant => variant.LegacyId)
                .ToArray();
            return variants.Length == 0 ? null : variants[random.Next(variants.Length)];
        }

        private static MinigameDefinition FirstOf(IReadOnlyList<MinigameDefinition> variants, params MinigameControlScheme[] schemes)
        {
            foreach (MinigameControlScheme scheme in schemes)
            {
                MinigameDefinition match = variants.FirstOrDefault(variant => variant.ControlScheme == scheme);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
    }
}
