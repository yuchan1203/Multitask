using System.Collections;
using System.Collections.Generic;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Minigames;
using Multitask.Session;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Multitask.Tests.PlayMode
{
    public sealed class CorePlayModeTests
    {
        [UnityTest]
        public IEnumerator FourTrainingSlotsThenFullRun_CompletesWithoutLeakingModuleState()
        {
            var root = new GameObject("M2PlayModeTest");
            MultitaskBootstrap bootstrap = root.AddComponent<MultitaskBootstrap>();
            var difficulty = ScriptableObject.CreateInstance<DifficultyDefinition>();
            difficulty.Configure(3, "Test Normal", 60f, 1f);
            var definitions = new List<MinigameDefinition>();
            var modules = new List<IMinigameModule>();
            var moduleObjects = new List<GameObject>();

            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                var definition = ScriptableObject.CreateInstance<MinigameDefinition>();
                definition.Configure($"play-test-{index}", $"Play Test {index}");
                definitions.Add(definition);

                var moduleObject = new GameObject($"TestModule{index}");
                var module = moduleObject.AddComponent<TestMinigameModule>();
                module.SetDefinition(definition);
                moduleObjects.Add(moduleObject);
                modules.Add(module);
            }

            yield return null;

            Assert.That(bootstrap.AppFlow.TryTransition(AppFlowState.Intro), Is.True);
            Assert.That(bootstrap.AppFlow.TryTransition(AppFlowState.MainMenu), Is.True);
            Assert.That(bootstrap.AppFlow.TryTransition(AppFlowState.DifficultySelect), Is.True);
            bootstrap.BeginSession(difficulty, definitions, modules);
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.SessionSetup));

            for (int slotIndex = 0; slotIndex < RunSession.RequiredSlotCount; slotIndex++)
            {
                bootstrap.StartTrainingSlot(slotIndex);
                for (int moduleIndex = 0; moduleIndex < modules.Count; moduleIndex++)
                {
                    Assert.That(modules[moduleIndex].IsRunning, Is.EqualTo(moduleIndex == slotIndex));
                }
                bootstrap.CompleteTrainingSlot(slotIndex);
                Assert.That(modules[slotIndex].IsRunning, Is.False);
            }

            bootstrap.StartFullRun();
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.FullRun));
            Assert.That(modules, Has.All.Matches<IMinigameModule>(module => module.IsRunning));

            bootstrap.TickSession(1.1f);
            Assert.That(bootstrap.Session.Phase, Is.EqualTo(RunPhase.Succeeded));
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(modules, Has.All.Matches<IMinigameModule>(module => !module.IsRunning));

            bootstrap.RetrySession();
            Assert.That(bootstrap.Session.Phase, Is.EqualTo(RunPhase.Ready));
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.SessionSetup));
            bootstrap.ReturnToMainMenu();
            Assert.That(bootstrap.Session.Phase, Is.EqualTo(RunPhase.Stopped));
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));

            Object.Destroy(root);
            foreach (GameObject moduleObject in moduleObjects)
            {
                Object.Destroy(moduleObject);
            }
            foreach (MinigameDefinition definition in definitions)
            {
                Object.Destroy(definition);
            }
            Object.Destroy(difficulty);
            yield return null;
        }

        private sealed class TestMinigameModule : MinigameModuleBase
        {
        }
    }
}
