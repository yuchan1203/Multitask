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
        public IEnumerator VeryHardSuccess_DoesNotRevealLegacyUnlockCode()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.AccountStore.IsolateInMemory();

            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            controller.SelectDifficulty(4);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.DifficultySelect));

            for (int sourceId = 1; sourceId <= 4; sourceId++)
            {
                controller.AccountStore.RecordClear(sourceId);
            }

            controller.SelectDifficulty(4);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.Session.Difficulty.SourceId, Is.EqualTo(5));
            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 120.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(controller.View.ResultTitle.text, Does.Not.Contain("1203"));
            Assert.That(controller.View.ResultSummary.text, Does.Not.Contain("1203"));
            Assert.That(controller.AccountStore.IsUnlocked(6), Is.True);

            controller.ReturnToMainMenu();
            yield return PlayModeBoot.Wait(controller);
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            controller.SelectDifficulty(0);
            yield return PlayModeBoot.Wait(controller);
            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.View.ResultTitle.text, Does.Not.Contain("1203"));
            Assert.That(controller.View.ResultSummary.text, Does.Not.Contain("1203"));
            yield return PlayModeBoot.Unload(controller);
        }

        private static IEnumerator CompleteRun(GameController controller, params float[] stageDurations)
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
