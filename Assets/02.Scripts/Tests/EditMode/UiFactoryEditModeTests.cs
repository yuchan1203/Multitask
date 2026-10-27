using System;
using System.Reflection;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;

namespace Multitask.Tests.EditMode
{
    public sealed class UiFactoryEditModeTests
    {
        [Test]
        public void Create_BuildsRequiredScreensSettingsAndFourSlots()
        {
            GameObject owner = new("UiFactoryCharacterizationOwner");
            try
            {
                Type factoryType = typeof(UiView).Assembly.GetType("Multitask.UI.UiFactory", throwOnError: true);
                MethodInfo create = factoryType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
                Assert.That(create, Is.Not.Null);

                UiView view = (UiView)create.Invoke(null, new object[] { owner.transform, "CHARACTERIZATION", true });

                Assert.That(view.Root, Is.Not.Null);
                Assert.That(view.Root.name, Is.EqualTo("MultitaskRuntimeUI"));
                Assert.That(view.Root.transform.parent, Is.EqualTo(owner.transform));
                Assert.That(view.IntroScreen, Is.Not.Null);
                Assert.That(view.MainMenuScreen, Is.Not.Null);
                Assert.That(view.DifficultyScreen, Is.Not.Null);
                Assert.That(view.SessionScreen, Is.Not.Null);
                Assert.That(view.ResultScreen, Is.Not.Null);
                Assert.That(view.CatalogScreen, Is.Not.Null);
                Assert.That(view.SettingsScreen, Is.Not.Null);
                Assert.That(view.SettingsScreen.activeSelf, Is.False);
                Assert.That(view.SettingsBackButton, Is.Not.Null);
                Assert.That(view.AccountCodeInput, Is.Not.Null);
                Assert.That(view.CloudEmailInput, Is.Not.Null);
                Assert.That(view.CloudPasswordInput, Is.Not.Null);
                Assert.That(view.SlotAreas, Has.Length.EqualTo(4));
                Assert.That(view.SlotPanels, Has.Length.EqualTo(4));
                Assert.That(view.SlotFlashes, Has.Length.EqualTo(4));
                Assert.That(view.SlotTitles, Has.Length.EqualTo(4));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(owner);
            }
        }
    }
}
