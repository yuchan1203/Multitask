using System.Collections;
using System.Collections.Generic;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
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

        [UnityTest]
        public IEnumerator M3VerticalSlice_FlowsThroughUiSuccessRetryFailureAndCatalog()
        {
            const string scenePath = "Assets/Multitask/Scenes/M3VerticalSlice.unity";
            AsyncOperation load = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;

            Scene scene = SceneManager.GetSceneByPath(scenePath);
            Assert.That(scene.IsValid(), Is.True);
            M3GameController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<M3GameController>();
                if (controller != null)
                {
                    break;
                }
            }

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Intro));
            Assert.That(controller.View.IntroScreen.activeSelf, Is.True);

            controller.CompleteIntro();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
            Assert.That(controller.View.MainMenuScreen.activeSelf, Is.True);
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.SessionSetup));
            Assert.That(controller.View.SessionScreen.activeSelf, Is.True);
            Assert.That(controller.Modules, Has.Count.EqualTo(RunSession.RequiredSlotCount));

            controller.SkipTraining();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.FullRun));
            Assert.That(controller.Modules, Has.All.Matches<IMinigameModule>(module => module.IsRunning));
            Assert.That(controller.View.InstructionOverlay.activeSelf, Is.False);
            controller.Bootstrap.TickSession(20f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(controller.View.ResultScreen.activeSelf, Is.True);
            Assert.That(controller.Modules, Has.All.Matches<IMinigameModule>(module => !module.IsRunning));

            controller.Retry();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.SessionSetup));
            controller.SkipTraining();
            controller.Bootstrap.ApplyDamage(1000f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Failure));
            controller.ReturnToMainMenu();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
            controller.OpenCatalog();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Catalog));
            Assert.That(controller.View.CatalogScreen.activeSelf, Is.True);
            controller.CloseCatalog();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));

            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            Assert.That(unload, Is.Not.Null);
            yield return unload;
        }

        [UnityTest]
        public IEnumerator M4MovementWave_LoadsFourFamiliesAndCompletesAFullRun()
        {
            const string scenePath = "Assets/Multitask/Scenes/M4MovementWave.unity";
            AsyncOperation load = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;

            Scene scene = SceneManager.GetSceneByPath(scenePath);
            Assert.That(scene.IsValid(), Is.True);
            M3GameController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<M3GameController>();
                if (controller != null) break;
            }

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.MilestoneLabel, Is.EqualTo("M4 MOVEMENT WAVE"));
            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);
            Assert.That(controller.Modules, Has.Count.EqualTo(4));
            Assert.That(controller.Modules[0], Is.TypeOf<LaneDodgeMinigameModule>());
            Assert.That(controller.Modules[1], Is.TypeOf<GridDodgeMinigameModule>());
            Assert.That(controller.Modules[2], Is.TypeOf<FlightMinigameModule>());
            Assert.That(controller.Modules[3], Is.TypeOf<JumpMinigameModule>());

            controller.SkipTraining();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.FullRun));
            Assert.That(controller.Modules, Has.All.Matches<IMinigameModule>(module => module.IsRunning));
            for (int frame = 0; frame < 30; frame++)
            {
                yield return null;
            }
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.FullRun));
            controller.Bootstrap.TickSession(20f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(controller.Modules, Has.All.Matches<IMinigameModule>(module => !module.IsRunning));

            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
            Assert.That(unload, Is.Not.Null);
            yield return unload;
        }

        private sealed class TestMinigameModule : MinigameModuleBase
        {
        }
    }
}
