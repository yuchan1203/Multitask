using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Minigames;
using Multitask.Session;
using Multitask.UI;
using Nobi.UiRoundedCorners;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Multitask.Tests.PlayMode
{
    public sealed class CorePlayModeTests
    {
        [UnityTest]
        public IEnumerator CumulativeStages_StartOneTwoThreeFourModulesWithoutHealing()
        {
            var root = new GameObject("CorePlayModeTest");
            MultitaskBootstrap bootstrap = root.AddComponent<MultitaskBootstrap>();
            DifficultyDefinition difficulty = ScriptableObject.CreateInstance<DifficultyDefinition>();
            difficulty.Configure(3, "Test Normal", 60f, 1f);
            var definitions = new List<MinigameDefinition>();
            var modules = new List<IMinigameModule>();
            var moduleObjects = new List<GameObject>();

            for (int index = 0; index < RunSession.RequiredSlotCount; index++)
            {
                MinigameDefinition definition = ScriptableObject.CreateInstance<MinigameDefinition>();
                definition.ConfigureLegacyVariant($"play-test-{index}", $"Play Test {index}", $"family-{index}", MinigameModuleKind.Dodge,
                    index == 0 ? MinigameControlScheme.ArrowHorizontal : index == 1 ? MinigameControlScheme.WasdHorizontal : index == 2 ? MinigameControlScheme.RightShiftAction : MinigameControlScheme.WasdVertical,
                    new[] { 1, 9, 33, 25 }[index], string.Empty);
                definitions.Add(definition);
                GameObject moduleObject = new($"TestModule{index}");
                TestMinigameModule module = moduleObject.AddComponent<TestMinigameModule>();
                module.SetDefinition(definition);
                moduleObjects.Add(moduleObject);
                modules.Add(module);
            }

            yield return null;
            bootstrap.AppFlow.TryTransition(AppFlowState.Intro);
            bootstrap.AppFlow.TryTransition(AppFlowState.MainMenu);
            bootstrap.AppFlow.TryTransition(AppFlowState.DifficultySelect);
            bootstrap.BeginSession(difficulty, definitions, modules);

            float healthAfterFirstStage = -1f;
            float[] durations = { 10f, 15f, 20f, 1f };
            for (int stage = 0; stage < RunSession.RequiredSlotCount; stage++)
            {
                bootstrap.BeginStageIntroduction();
                bootstrap.StartNextStage();
                Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageRunning));
                for (int moduleIndex = 0; moduleIndex < modules.Count; moduleIndex++)
                {
                    Assert.That(modules[moduleIndex].IsRunning, Is.EqualTo(moduleIndex <= stage));
                }
                if (stage == 0)
                {
                    bootstrap.ApplyDamage(7f);
                    healthAfterFirstStage = bootstrap.Session.Health;
                }
                bootstrap.TickSession(durations[stage] + 0.1f);
                if (stage < RunSession.RequiredSlotCount - 1)
                {
                    Assert.That(bootstrap.Session.Phase, Is.EqualTo(RunPhase.Ready));
                    Assert.That(bootstrap.Session.Health, Is.EqualTo(healthAfterFirstStage));
                }
            }
            Assert.That(bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(modules, Has.All.Matches<IMinigameModule>(module => !module.IsRunning));

            Object.Destroy(root);
            foreach (GameObject moduleObject in moduleObjects) Object.Destroy(moduleObject);
            foreach (MinigameDefinition definition in definitions) Object.Destroy(definition);
            Object.Destroy(difficulty);
            yield return null;
        }

        [UnityTest]
        public IEnumerator MainScene_UsesRoundedUiAndStartsReproducibleLegacyCombination()
        {
            const string scenePath = "Assets/Multitask/Scenes/Main.unity";
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            yield return null;
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            M3GameController controller = FindController(scene);
            GameAudioService audio = controller.GetComponent<GameAudioService>();

            Assert.That(controller.AvailableDefinitions.Count, Is.EqualTo(26));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);
            Assert.That(controller.View.StartButton.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            Assert.That(controller.View.UnlockPanel.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            Assert.That(controller.View.InstructionOverlay.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            Assert.That(controller.View.FinalCodePanel.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.MainMusic));

            controller.CompleteIntro();
            controller.OpenCatalog();
            string firstCatalogPage = controller.View.CatalogDetailText.text;
            controller.NextCatalogPage();
            Assert.That(controller.View.CatalogDetailText.text, Is.Not.EqualTo(firstCatalogPage));
            controller.CloseCatalog();
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);

            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            int previousSeed = controller.CurrentSeed;
            controller.NewCombination();
            Assert.That(controller.CurrentSeed, Is.EqualTo(previousSeed + 1));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);

            yield return SceneManager.UnloadSceneAsync(scene);
        }

        public static IEnumerator CompleteRun(M3GameController controller, params float[] stageDurations)
        {
            foreach (float duration in stageDurations)
            {
                controller.StartCurrentStage();
                controller.Bootstrap.TickSession(duration);
                yield return null;
            }
        }

        private static M3GameController FindController(Scene scene)
        {
            M3GameController controller = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<M3GameController>()).FirstOrDefault(value => value != null);
            Assert.That(controller, Is.Not.Null);
            return controller;
        }

        private sealed class TestMinigameModule : MinigameModuleBase { }
    }
}
