using System.Collections.Generic;
using System.Linq;
using Multitask.Data;
using Multitask.Progress;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class PracticeEditModeTests
    {
        private const string VariantFolder = "Assets/07.Datas/Variants";
        private const string CatalogPath = "Assets/07.Datas/Catalog/Catalog.asset";

        [TearDown]
        public void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [Test]
        public void Options_AreRandomThenLeftHandThenRightHand()
        {
            MinigameDefinition[] catchVariants = Family("catch");
            PracticeOption[] options = PracticeOptions.For(catchVariants);

            Assert.That(options, Has.Length.EqualTo(PracticeOptions.Count));
            Assert.That(options[0].IsRandom, Is.True);
            Assert.That(options[0].Label, Is.EqualTo("랜덤"));
            Assert.That(options[1].Variant.ControlScheme, Is.EqualTo(MinigameControlScheme.WasdHorizontal));
            Assert.That(options[1].Label, Is.EqualTo("A / D"));
            Assert.That(options[2].Variant.ControlScheme, Is.EqualTo(MinigameControlScheme.ArrowHorizontal));
            Assert.That(options[2].Label, Is.EqualTo("방향키"));
        }

        [Test]
        public void Options_CoverEveryCatalogFamily()
        {
            CatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            MinigameDefinition[] variants = LoadVariants();
            var families = new HashSet<string>(variants.Select(variant => variant.FamilyId));

            for (int page = 0; page < catalog.PageCount; page++)
            {
                string familyId = catalog.GetFamilyId(page);
                Assert.That(families, Does.Contain(familyId), $"Catalog page {page + 1} ({catalog.GetFamilyName(page)})");
                PracticeOption[] options = PracticeOptions.For(variants.Where(variant => variant.FamilyId == familyId).ToArray());
                Assert.That(options[1].Variant, Is.Not.Null, $"{familyId} needs a left-hand option");
                Assert.That(options[2].Variant, Is.Not.Null, $"{familyId} needs a right-hand option");
                Assert.That(options[1].Variant, Is.Not.SameAs(options[2].Variant));
            }
        }

        [Test]
        public void Options_ActionFamiliesUseActionKeyNames()
        {
            PracticeOption[] options = PracticeOptions.For(Family("jump"));

            Assert.That(options[1].Variant.ControlScheme, Is.EqualTo(MinigameControlScheme.RightShiftAction));
            Assert.That(options[1].Label, Does.StartWith("동작 A").And.Contain("NUMPAD 0"));
            Assert.That(options[2].Variant.ControlScheme, Is.EqualTo(MinigameControlScheme.SpaceAction));
            Assert.That(options[2].Label, Does.StartWith("동작 B").And.Contain("SPACE"));
        }

        [Test]
        public void Resolve_RandomPicksFromTheFamilyOnly()
        {
            MinigameDefinition[] dodge = Family("dodge");
            PracticeOption random = PracticeOptions.For(dodge)[0];
            var picked = new HashSet<MinigameDefinition>();
            var rng = new System.Random(7);
            for (int attempt = 0; attempt < 200; attempt++)
            {
                picked.Add(PracticeOptions.Resolve(random, dodge, rng));
            }

            Assert.That(picked, Is.EquivalentTo(dodge));
        }

        private static MinigameDefinition[] Family(string familyId)
        {
            return LoadVariants().Where(variant => variant.FamilyId == familyId).ToArray();
        }

        private static MinigameDefinition[] LoadVariants()
        {
            return AssetDatabase.FindAssets("t:MinigameDefinition", new[] { VariantFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<MinigameDefinition>)
                .Where(variant => variant != null)
                .ToArray();
        }
    }
}
