using System.Collections;
using System.Linq;
using Multitask.Core;
using Multitask.Progress;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Multitask.Tests.PlayMode
{
    public sealed class ProgressPlayModeTests
    {
        [SetUp]
        public void SetUp()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            ActionKeyMap.ResetToDefaults();
        }

        [UnityTest]
        public IEnumerator Settings_AccountCodeRoundTripAndRemapUpdateLabels()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenSettings();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Settings));
            Assert.That(controller.View.AccountCodeInput.text, Does.StartWith(AccountCodeCodec.Prefix));
            Assert.That(controller.View.CloudLoginButton, Is.Not.Null);
            Assert.That(controller.View.CloudLogoutButton, Is.Not.Null);
            Assert.That(controller.View.CloudAccountStatus.text, Does.Contain("로그인하지"));
            Assert.That(ButtonLabel(controller.View.ActionRightShiftButton), Does.Contain("NUMPAD 0"));
            Assert.That(ButtonLabel(controller.View.ActionSpaceButton), Does.Contain("SPACE"));

            string before = controller.AccountStore.ToJson();
            controller.View.AccountCodeInput.text = "not-a-valid-code";
            controller.ApplyAccountCode();
            Assert.That(controller.AccountStore.ToJson(), Is.EqualTo(before));
            Assert.That(controller.View.AccountCodeFeedback.text, Does.Contain("올바르지").Or.Contain("MT6-"));

            PlayerAccountState incoming = PlayerAccountState.CreateDefault();
            incoming.Get(1).plays = 3;
            incoming.Get(1).clears = 1;
            incoming.actionSpace = "Enter";
            controller.View.AccountCodeInput.text = AccountCodeCodec.Encode(incoming);
            controller.ApplyAccountCode();
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(3));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(1));
            Assert.That(ActionKeyMap.SpaceKey, Is.EqualTo(Key.Enter));
            Assert.That(ButtonLabel(controller.View.ActionSpaceButton), Does.Contain("ENTER"));

            controller.CloseSettings();
            yield return PlayModeBoot.Wait(controller);
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.DifficultyPageIndex, Is.EqualTo(1), "opens on the hardest unlocked difficulty");
            Assert.That(controller.View.DifficultyStartButton.interactable, Is.True);
            controller.PickDifficulty(0);
            string easy = controller.View.DifficultyDetailText.text;
            Assert.That(easy, Does.Contain("3회"));
            Assert.That(easy, Does.Contain("1회"));
            controller.PickDifficulty(2);
            Assert.That(controller.View.DifficultyStartButton.interactable, Is.False);
            Assert.That(controller.View.DifficultyRowNames[2].text, Does.Contain("잠김"));

            controller.SelectDifficulty(2);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.DifficultySelect));
            controller.BackFromDifficulty();
            yield return PlayModeBoot.Wait(controller);
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            bool sawEnter = false;
            for (int page = 0; page < 11; page++)
            {
                if (controller.View.CatalogDetailText.text.Contains("ENTER"))
                {
                    sawEnter = true;
                }

                controller.NextCatalogPage();
            }

            Assert.That(sawEnter, Is.True);
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Retry_ProductModeDrawsNewSeed()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: false, seed: 42);

            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            controller.SelectDifficulty(0);
            yield return PlayModeBoot.Wait(controller);
            yield return CorePlayModeTests.CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            int previousSeed = controller.CurrentSeed;

            controller.Retry();
            Assert.That(controller.CurrentSeed, Is.Not.EqualTo(previousSeed));
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(2));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(1));
            Assert.That(controller.AccountStore.BestClearHealth(1), Is.GreaterThan(0f), "a clear records the health that was left");
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageIntroduction));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);

            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        private static string ButtonLabel(Button button)
        {
            return button.GetComponentInChildren<TMP_Text>().text;
        }
    }
}
