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
    public sealed class Phase6PlayModeTests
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
            const string scenePath = "Assets/Multitask/Scenes/Main.unity";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            yield return null;
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            M3GameController controller = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<M3GameController>())
                .First(value => value != null);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenSettings();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Settings));
            Assert.That(controller.View.AccountCodeInput.text, Does.StartWith(AccountCodeCodec.Prefix));
            Assert.That(controller.View.CloudLoginButton, Is.Not.Null);
            Assert.That(controller.View.CloudLogoutButton, Is.Not.Null);
            Assert.That(controller.View.CloudAccountStatus.text, Does.Contain("로그인하지"));
            Assert.That(ButtonLabel(controller.View.ActionRightShiftButton), Does.Contain("RIGHT SHIFT"));
            Assert.That(ButtonLabel(controller.View.ActionSpaceButton), Does.Contain("SPACE"));
            Assert.That(controller.View.AccountCodeInput.text, Does.Not.Contain("1203"));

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
            Assert.That(ButtonLabel(controller.View.IntroContinueButton), Does.Contain("ENTER"));

            controller.CloseSettings();
            controller.OpenDifficultySelect();
            Assert.That(controller.View.DifficultyButtons[0].interactable, Is.True);
            Assert.That(controller.View.DifficultyButtons[1].interactable, Is.True);
            Assert.That(controller.View.DifficultyButtons[2].interactable, Is.False);
            string easy = controller.View.DifficultyButtons[0].GetComponentInChildren<TMP_Text>().text;
            Assert.That(easy, Does.Contain("플레이 3"));
            Assert.That(easy, Does.Contain("클리어 1"));
            Assert.That(controller.View.DifficultyButtons[2].GetComponentInChildren<TMP_Text>().text, Does.Contain("잠김"));
            foreach (Button button in controller.View.DifficultyButtons)
            {
                Assert.That(button.GetComponentInChildren<TMP_Text>().text, Does.Not.Contain("1203"));
            }

            controller.SelectDifficulty(2);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.DifficultySelect));
            controller.BackFromDifficulty();
            controller.OpenCatalog();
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
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator Retry_ProductModeDrawsNewSeed()
        {
            const string scenePath = "Assets/Multitask/Scenes/Main.unity";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            yield return null;
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            M3GameController controller = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<M3GameController>())
                .First(value => value != null);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: false, seed: 42);

            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);
            yield return CorePlayModeTests.CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            int previousSeed = controller.CurrentSeed;

            controller.Retry();
            Assert.That(controller.CurrentSeed, Is.Not.EqualTo(previousSeed));
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(2));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(1));
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageIntroduction));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);

            controller.AccountStore.IsolateInMemory();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static string ButtonLabel(Button button)
        {
            return button.GetComponentInChildren<TMP_Text>().text;
        }
    }
}
