using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Tests.EditMode
{
    /// <summary>Settings screen in the toy theme (GAME_DESIGN_SPEC §14, §17): a page list plus one page at a time.</summary>
    public sealed class SettingsLayoutEditModeTests
    {
        private static UiView Build(GameObject owner) => UiLayout.BuildForPrefab(owner.transform, UiHalf.Setting).View;

        [Test]
        public void SettingUi_BuildsThePagesInTheToyTheme()
        {
            var owner = new GameObject("SettingsLayoutTest");
            try
            {
                UiView view = Build(owner);
                Assert.That(view.SettingsRows, Has.Length.EqualTo(SettingsPresenter.PageCount));
                Assert.That(view.SettingsRowNames, Has.Length.EqualTo(SettingsPresenter.PageCount));
                Assert.That(view.SettingsPages, Has.Length.EqualTo(SettingsPresenter.PageCount));
                Assert.That(view.SettingsHeaderTitle, Is.Not.Null);
                Assert.That(view.ActionKeyFeedback, Is.Not.Null);
                Assert.That(view.SettingsScreen.GetComponent<Image>().color, Is.EqualTo(MenuTheme.Paper));
                Assert.That(view.SettingsScreen.GetComponentsInChildren<MenuZigzagMotion>(true), Is.Empty);

                // Apply is the screen's single red main action; the other buttons are white blocks.
                Assert.That(((Image)view.AccountCodeApplyButton.targetGraphic).color, Is.EqualTo(MenuTheme.PrimaryAction));
                Assert.That(((Image)view.SettingsBackButton.targetGraphic).color, Is.EqualTo(MenuTheme.Block));
                Assert.That(((Image)view.CloudLoginButton.targetGraphic).color, Is.EqualTo(MenuTheme.Block));

                // Every control lives on the page the spec assigns it to.
                Assert.That(view.EffectsToggleButton.transform.IsChildOf(view.SettingsPages[0].transform));
                Assert.That(view.MusicVolumeUpButton.transform.IsChildOf(view.SettingsPages[0].transform));
                Assert.That(view.ActionSpaceButton.transform.IsChildOf(view.SettingsPages[1].transform));
                Assert.That(view.AccountCodeInput.transform.IsChildOf(view.SettingsPages[2].transform));
                Assert.That(view.CloudEmailInput.transform.IsChildOf(view.SettingsPages[3].transform));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SettingsPresenter_ShowsOnlyTheSelectedPageAndWraps()
        {
            var owner = new GameObject("SettingsPresenterTest");
            try
            {
                UiView view = Build(owner);
                var presenter = new SettingsPresenter(view);
                presenter.Reset();
                Assert.That(presenter.CurrentIndex, Is.EqualTo(0));
                AssertOnlyPageActive(view, 0);
                Assert.That(view.SettingsHeaderTitle.text, Does.Contain("소리"));
                Assert.That(view.SettingsHeaderInfo.text, Does.Contain($"01 / {SettingsPresenter.PageCount:00}"));
                Assert.That(view.SettingsRowFills[0].color, Is.EqualTo(MenuTheme.Blue));
                Assert.That(view.SettingsRowFills[1].color, Is.EqualTo(MenuTheme.Block));

                Assert.That(presenter.SelectPage(2), Is.True);
                AssertOnlyPageActive(view, 2);
                Assert.That(view.SettingsRowFills[2].color, Is.EqualTo(MenuTheme.Blue));
                Assert.That(view.SettingsRowFills[0].color, Is.EqualTo(MenuTheme.Block));
                Assert.That(presenter.SelectPage(2), Is.False, "Selecting the shown page changes nothing.");
                Assert.That(presenter.SelectPage(SettingsPresenter.PageCount), Is.False);

                presenter.Reset();
                presenter.PreviousPage();
                Assert.That(presenter.CurrentIndex, Is.EqualTo(SettingsPresenter.PageCount - 1));
                presenter.NextPage();
                Assert.That(presenter.CurrentIndex, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        private static void AssertOnlyPageActive(UiView view, int expected)
        {
            for (int page = 0; page < view.SettingsPages.Length; page++)
            {
                Assert.That(view.SettingsPages[page].activeSelf, Is.EqualTo(page == expected), $"page {page}");
            }
        }
    }
}
