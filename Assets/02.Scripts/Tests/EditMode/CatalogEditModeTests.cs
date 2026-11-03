using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Data;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    /// <summary>Catalog rules from GAME_DESIGN_SPEC §6.3 and the toy theme in §17.</summary>
    public sealed class CatalogEditModeTests
    {
        private const string CatalogPath = "Assets/07.Datas/Catalog/Catalog.asset";
        private const string VariantFolder = "Assets/07.Datas/Variants";

        private static List<MinigameDefinition> LoadVariants()
        {
            return AssetDatabase.FindAssets("t:MinigameDefinition", new[] { VariantFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<MinigameDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(definition => definition != null)
                .ToList();
        }

        [Test]
        public void ControlGroups_MatchTheSpecTable()
        {
            List<MinigameDefinition> variants = LoadVariants();
            var expected = new Dictionary<string, CatalogControlGroup>
            {
                ["dodge"] = CatalogControlGroup.Axis,
                ["shoot"] = CatalogControlGroup.Axis,
                ["catch"] = CatalogControlGroup.Axis,
                ["lane-dodge"] = CatalogControlGroup.Axis,
                ["balance"] = CatalogControlGroup.Axis,
                ["enter"] = CatalogControlGroup.TwoAxis,
                ["xy-dodge"] = CatalogControlGroup.TwoAxis,
                ["click"] = CatalogControlGroup.Action,
                ["jump"] = CatalogControlGroup.Action,
                ["archery"] = CatalogControlGroup.Action,
                ["fly"] = CatalogControlGroup.Action
            };

            CatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogPath);
            Assert.That(catalog.PageCount, Is.EqualTo(expected.Count));
            for (int page = 0; page < catalog.PageCount; page++)
            {
                string familyId = catalog.GetFamilyId(page);
                Assert.That(CatalogControlGroups.Of(familyId, variants), Is.EqualTo(expected[familyId]), familyId);
            }

            Assert.That(CatalogControlGroups.HasVerticalVariant("catch", variants), Is.True);
            Assert.That(CatalogControlGroups.HasVerticalVariant("balance", variants), Is.False);
            Assert.That(CatalogControlGroups.HasVerticalVariant("enter", variants), Is.False);
            Assert.That(CatalogControlGroups.KindOf("catch", variants), Is.EqualTo(MinigameModuleKind.Catch));
        }

        [Test]
        public void FormatDetail_DropsTheHeadingAndBoldsTheSectionLabels()
        {
            string formatted = CatalogPresenter.FormatDetail("04 / 11  받기\n\n조작  방향키 또는 A D\n목표  받으세요\n위험  놓치면 HP 감소");

            Assert.That(formatted, Is.EqualTo("<b>조작</b>   방향키 또는 A D\n<b>목표</b>   받으세요\n<b>위험</b>   놓치면 HP 감소"));
            Assert.That(CatalogPresenter.FormatDetail(string.Empty), Is.Empty);
        }

        [Test]
        public void EveryPageHasADetailForAllThreeSections()
        {
            CatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogPath);
            for (int page = 0; page < catalog.PageCount; page++)
            {
                string detail = CatalogPresenter.FormatDetail(catalog.GetDescription(page));
                Assert.That(detail, Does.Contain("<b>조작</b>").And.Contain("<b>목표</b>").And.Contain("<b>위험</b>"), catalog.GetFamilyName(page));
                Assert.That(detail, Does.Not.Contain(" / 11"), catalog.GetFamilyName(page));
            }
        }

        [Test]
        public void Videos_EveryFamilyHasOneWithItsPoster()
        {
            CatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<CatalogDefinition>(CatalogPath);
            for (int page = 0; page < catalog.PageCount; page++)
            {
                string familyId = catalog.GetFamilyId(page);
                bool hasVideo = File.Exists(Path.Combine(Application.streamingAssetsPath, CatalogVideoPlayer.RelativePath(familyId)));
                Texture2D poster = CatalogVideoPlayer.LoadPoster(familyId);
                Assert.That(hasVideo, Is.True, $"{familyId}: missing StreamingAssets/{CatalogVideoPlayer.RelativePath(familyId)}");
                Assert.That(poster, Is.Not.Null, $"{familyId}: missing its poster");
                Assert.That(poster.width, Is.EqualTo(CatalogVideoPlayer.Width / 2), familyId);
                Assert.That(poster.height, Is.EqualTo(CatalogVideoPlayer.Height / 2), familyId);
            }

        }

        [Test]
        public void GuideUi_BuildsTheListDetailLayoutInTheToyTheme()
        {
            var owner = new GameObject("CatalogLayoutTest");
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform, UiHalf.Guide).View;
                Assert.That(view.CatalogRows, Has.Length.EqualTo(CatalogDefinition.RequiredPageCount));
                Assert.That(view.CatalogRowNames, Has.Length.EqualTo(CatalogDefinition.RequiredPageCount));
                Assert.That(view.CatalogVideoImage, Is.Not.Null);
                Assert.That(view.CatalogVideoImage.name, Is.EqualTo("CatalogVideo"));
                Assert.That(view.CatalogHeaderTitle, Is.Not.Null);
                Assert.That(view.CatalogDetailText, Is.Not.Null);
                Assert.That(view.CatalogScreen.GetComponent<UnityEngine.UI.Image>().color, Is.EqualTo(MenuTheme.Paper));
                Assert.That(view.CatalogScreen.GetComponentsInChildren<MenuZigzagMotion>(true), Is.Empty);

                // Practice is the screen's single red main action; the other buttons are white blocks.
                UnityEngine.UI.Image practiceFill = (UnityEngine.UI.Image)view.CatalogPracticeButton.targetGraphic;
                Assert.That(practiceFill.color, Is.EqualTo(MenuTheme.PrimaryAction));
                Assert.That(((UnityEngine.UI.Image)view.CatalogBackButton.targetGraphic).color, Is.EqualTo(MenuTheme.Block));

                // No colour code: header and tags are the screen colour / white, the control group is a shape.
                Assert.That(view.CatalogHeader.color, Is.EqualTo(MenuTheme.Green));
                Assert.That(view.CatalogRowShapes, Has.Length.EqualTo(CatalogDefinition.RequiredPageCount * 3));
                Assert.That(view.CatalogHeaderShapes, Has.Length.EqualTo(3));
                Assert.That(view.CatalogRowTags.Select(tag => tag.color), Has.All.EqualTo(MenuTheme.Block));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
