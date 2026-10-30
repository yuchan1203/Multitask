using System.Collections.Generic;
using Multitask.Data;

namespace Multitask.UI
{
    /// <summary>How a family is controlled, for the catalog's colour coding (GAME_DESIGN_SPEC §6.3).</summary>
    public enum CatalogControlGroup
    {
        Axis = 0,
        TwoAxis = 1,
        Action = 2
    }

    public static class CatalogControlGroups
    {
        /// <summary>The group of a family, read from its variants' control schemes.</summary>
        public static CatalogControlGroup Of(string familyId, IEnumerable<MinigameDefinition> variants)
        {
            CatalogControlGroup group = CatalogControlGroup.Axis;
            foreach (MinigameDefinition variant in Variants(familyId, variants))
            {
                switch (variant.ControlScheme)
                {
                    case MinigameControlScheme.ArrowTwoAxis:
                    case MinigameControlScheme.WasdTwoAxis:
                        return CatalogControlGroup.TwoAxis;
                    case MinigameControlScheme.RightShiftAction:
                    case MinigameControlScheme.SpaceAction:
                        group = CatalogControlGroup.Action;
                        break;
                }
            }

            return group;
        }

        /// <summary>True when one of the family's variants plays on the vertical axis (§5).</summary>
        public static bool HasVerticalVariant(string familyId, IEnumerable<MinigameDefinition> variants)
        {
            foreach (MinigameDefinition variant in Variants(familyId, variants))
            {
                if (variant.ControlScheme is MinigameControlScheme.ArrowVertical or MinigameControlScheme.WasdVertical)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Module kind of the family's first variant (for its slot theme colour), or Unknown.</summary>
        public static MinigameModuleKind KindOf(string familyId, IEnumerable<MinigameDefinition> variants)
        {
            foreach (MinigameDefinition variant in Variants(familyId, variants))
            {
                return variant.ModuleKind;
            }

            return MinigameModuleKind.Unknown;
        }

        private static IEnumerable<MinigameDefinition> Variants(string familyId, IEnumerable<MinigameDefinition> variants)
        {
            if (variants == null || string.IsNullOrEmpty(familyId))
            {
                yield break;
            }

            foreach (MinigameDefinition variant in variants)
            {
                if (variant != null && variant.FamilyId == familyId)
                {
                    yield return variant;
                }
            }
        }
    }
}
