using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Data;

namespace Multitask.Session
{
    public sealed class CombinationGenerator
    {
        public MinigameDefinition[] Generate(IReadOnlyList<MinigameDefinition> definitions, int seed)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            List<MinigameDefinition> candidates = definitions
                .Where(definition => definition != null && definition.IsPlayableVariant)
                .OrderBy(definition => definition.LegacyId)
                .ToList();
            if (candidates.Count < RunSession.RequiredSlotCount)
            {
                throw new InvalidOperationException("At least four playable legacy variants are required.");
            }
            if (candidates.Select(definition => definition.LegacyId).Distinct().Count() != candidates.Count)
            {
                throw new InvalidOperationException("Each playable legacy variant must have a unique legacy ID.");
            }

            var random = new Random(seed);
            Shuffle(candidates, random);

            var result = new MinigameDefinition[RunSession.RequiredSlotCount];
            if (!TryFill(0, candidates, result, new HashSet<string>(StringComparer.Ordinal), InputChannel.None))
            {
                throw new InvalidOperationException($"No valid four-game combination exists for seed {seed}.");
            }

            // First-fit fills later slots with whatever the constrained bands leave over, so 2-axis games
            // would almost never be introduced last. Shuffling the chosen four keeps slot order unbiased.
            ShuffleSlots(result, random);
            if (!IsValid(result))
            {
                throw new InvalidOperationException($"Generated combination for seed {seed} failed family or input-band validation.");
            }
            return result;
        }

        public static bool IsValid(IReadOnlyList<MinigameDefinition> definitions)
        {
            if (definitions == null || definitions.Count != RunSession.RequiredSlotCount || definitions.Any(item => item == null))
            {
                return false;
            }

            bool uniqueFamilies = definitions.Select(item => item.FamilyId).Distinct(StringComparer.Ordinal).Count() == definitions.Count;
            bool uniqueLegacyIds = definitions.Select(item => item.LegacyId).Distinct().Count() == definitions.Count;
            bool uniqueRightShift = definitions.Count(item => item.ControlScheme == MinigameControlScheme.RightShiftAction) <= 1;
            bool uniqueSpace = definitions.Count(item => item.ControlScheme == MinigameControlScheme.SpaceAction) <= 1;
            InputChannel used = InputChannel.None;
            foreach (MinigameDefinition definition in definitions)
            {
                if ((used & definition.InputChannels) != 0)
                {
                    return false;
                }
                used |= definition.InputChannels;
            }
            return uniqueFamilies && uniqueLegacyIds && uniqueRightShift && uniqueSpace;
        }

        private static bool TryFill(int slot, IReadOnlyList<MinigameDefinition> candidates,
            MinigameDefinition[] result, HashSet<string> families, InputChannel usedChannels)
        {
            if (slot >= RunSession.RequiredSlotCount)
            {
                return true;
            }

            foreach (MinigameDefinition candidate in candidates)
            {
                if (families.Contains(candidate.FamilyId) || (usedChannels & candidate.InputChannels) != 0)
                {
                    continue;
                }

                result[slot] = candidate;
                families.Add(candidate.FamilyId);
                if (TryFill(slot + 1, candidates, result, families, usedChannels | candidate.InputChannels))
                {
                    return true;
                }
                families.Remove(candidate.FamilyId);
            }
            return false;
        }

        private static void ShuffleSlots(MinigameDefinition[] slots, Random random)
        {
            for (int index = slots.Length - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                (slots[index], slots[swapIndex]) = (slots[swapIndex], slots[index]);
            }
        }

        private static void Shuffle(List<MinigameDefinition> list, Random random)
        {
            for (int index = list.Count - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                (list[index], list[swapIndex]) = (list[swapIndex], list[index]);
            }
        }
    }
}
