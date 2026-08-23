using System.Collections;
using System.Linq;
using Multitask.Core;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Multitask.Tests.PlayMode
{
    public sealed class VeryHardCodeRevealPlayModeTests
    {
        [UnityTest]
        public IEnumerator VeryHardSuccess_Reveals1203_OnlyOnItsSuccessResult()
        {
            const string scenePath = "Assets/Multitask/Scenes/Main.unity";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            yield return null;
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            M3GameController controller = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<M3GameController>()).First(value => value != null);
            controller.AccountStore.IsolateInMemory();

            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(4);
            Assert.That(controller.Bootstrap.Session.Difficulty.SourceId, Is.EqualTo(5));
            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 120.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(controller.View.FinalCodePanel.activeSelf, Is.True);
            Assert.That(controller.View.FinalCodeText.text.Replace(" ", string.Empty), Is.EqualTo("1203"));

            controller.ReturnToMainMenu();
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);
            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.View.FinalCodePanel.activeSelf, Is.False);
            Assert.That(controller.View.ResultSummary.gameObject.activeSelf, Is.True);
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static IEnumerator CompleteRun(M3GameController controller, params float[] stageDurations)
        {
            foreach (float duration in stageDurations)
            {
                controller.StartCurrentStage();
                controller.Bootstrap.TickSession(duration);
                yield return null;
            }
        }
    }
}
