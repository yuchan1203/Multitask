using System.Collections.Generic;
using Multitask.Data;
using Multitask.Progress;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Tests.EditMode
{
    /// <summary>Difficulty screen in the toy theme (GAME_DESIGN_SPEC §11, §17): a list, a detail card, a yellow start button.</summary>
    public sealed class DifficultyLayoutEditModeTests
    {
        private static readonly float[] Health = { 100f, 80f, 60f, 40f, 20f, 1f };
        private static readonly float[] Seconds = { 10f, 30f, 60f, 90f, 120f, 150f };

        private static List<DifficultyDefinition> CreateDefinitions()
        {
            var list = new List<DifficultyDefinition>();
            for (int index = 0; index < Health.Length; index++)
            {
                DifficultyDefinition definition = ScriptableObject.CreateInstance<DifficultyDefinition>();
                definition.Configure(index + 1, $"난이도{index + 1}", Health[index], Seconds[index]);
                list.Add(definition);
            }

            return list;
        }

        [Test]
        public void TitleUi_BuildsTheDifficultyListAndDetailInTheToyTheme()
        {
            var owner = new GameObject("DifficultyLayoutTest");
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform, UiHalf.Title).View;
                Assert.That(view.DifficultyRows, Has.Length.EqualTo(6));
                Assert.That(view.DifficultyRowNames, Has.Length.EqualTo(6));
                Assert.That(view.DifficultyDetailText, Is.Not.Null);
                Assert.That(view.DifficultyHeader.color, Is.EqualTo(MenuTheme.Red), "the screen colour of the difficulty screen");
                Assert.That(view.DifficultyScreen.GetComponent<Image>().color, Is.EqualTo(MenuTheme.Paper));
                Assert.That(view.DifficultyScreen.GetComponentsInChildren<MenuZigzagMotion>(true), Is.Empty);
                Assert.That(((Image)view.DifficultyStartButton.targetGraphic).color, Is.EqualTo(MenuTheme.PrimaryAction));
                Assert.That(((Image)view.DifficultyBackButton.targetGraphic).color, Is.EqualTo(MenuTheme.Block));
                Assert.That(view.DifficultyScreen.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void DifficultyPresenter_OpensOnTheHighestUnlockedAndShowsLockedOnesWithoutStart()
        {
            var owner = new GameObject("DifficultyPresenterTest");
            List<DifficultyDefinition> definitions = CreateDefinitions();
            try
            {
                UiView view = UiLayout.BuildForPrefab(owner.transform, UiHalf.Title).View;
                PlayerAccountStore store = PlayerAccountStore.CreateIsolated();
                var presenter = new DifficultyPresenter(view, store, () => definitions);

                presenter.OpenAtHighestUnlocked();
                Assert.That(presenter.SelectedIndex, Is.Zero);
                Assert.That(view.DifficultyStartButton.interactable, Is.True);
                Assert.That(view.DifficultyRowFills[0].color, Is.EqualTo(MenuTheme.Red));
                Assert.That(view.DifficultyRowNames[1].text, Does.Contain("잠김"));
                Assert.That(view.DifficultyRowFills[1].color, Is.EqualTo(MenuTheme.Paper), "a locked row is paper");

                store.RecordClear(1, 72f);
                presenter.OpenAtHighestUnlocked();
                Assert.That(presenter.SelectedIndex, Is.EqualTo(1));
                Assert.That(presenter.Select(0), Is.True);
                Assert.That(view.DifficultyDetailText.text, Does.Contain("72 / 100"));
                Assert.That(presenter.Select(0), Is.False, "picking the shown row changes nothing");

                Assert.That(presenter.Select(3), Is.True);
                Assert.That(presenter.IsSelectedUnlocked, Is.False);
                Assert.That(view.DifficultyStartButton.interactable, Is.False);
                Assert.That(view.DifficultyHeaderInfo.text, Does.Contain("잠김"));
                Assert.That(view.DifficultyDetailText.text, Does.Contain("난이도3"), "the lock message names the previous difficulty");

                presenter.Select(5);
                presenter.Next();
                Assert.That(presenter.SelectedIndex, Is.Zero, "the list wraps");
                presenter.Previous();
                Assert.That(presenter.SelectedIndex, Is.EqualTo(5));
            }
            finally
            {
                foreach (DifficultyDefinition definition in definitions) Object.DestroyImmediate(definition);
                Object.DestroyImmediate(owner);
            }
        }
    }
}
