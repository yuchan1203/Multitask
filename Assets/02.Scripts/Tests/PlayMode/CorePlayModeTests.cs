using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Multitask.Audio;
using Multitask.Bootstrap;
using Multitask.Core;
using Multitask.Data;
using Multitask.Gameplay;
using Multitask.Minigames;
using Multitask.Session;
using Multitask.UI;
using Nobi.UiRoundedCorners;
using NUnit.Framework;
using TMPro;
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
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            // Product default uses random seeds; lock seed for reproducible PlayMode assertions.
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);
            GameAudioService audio = controller.GetComponent<GameAudioService>();

            Assert.That(controller.AvailableDefinitions.Count, Is.EqualTo(30));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);
            Assert.That(controller.UseFixedSeedForTesting, Is.True);
            Assert.That(controller.CurrentSeed, Is.EqualTo(1));
            Assert.That(controller.View.DifficultyBackButton.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            Assert.That(controller.GameSprites.AssignedStateSpriteCount, Is.EqualTo(30));
            Assert.That(controller.GameSprites.CatchItems, Has.Length.EqualTo(7));
            AssertBundledFont(controller.View.Root);

            // The intro is the video on black; the old logo screen (logo, subtitle, start button) is gone.
            Assert.That(controller.View.IntroScreen.GetComponentsInChildren<TMP_Text>(true).Select(text => text.name),
                Is.EquivalentTo(new[] { "IntroSkipHint" }));

            controller.CompleteIntro();
            // Checked at the end so a missing audio import (LFS) does not hide the UI checks below.
            bool introMusicAtBoot = audio.CurrentMusic == audio.HiddenMusic && audio.HiddenMusic != null;
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            string firstCatalogPage = controller.View.CatalogDetailText.text;
            for (int page = 0; page < 11; page++)
            {
                Assert.That(RuntimeFontProvider.SupportsText(controller.View.CatalogDetailText.text, out uint missingUnicode), Is.True,
                    $"Catalog page {page + 1} is missing U+{missingUnicode:X4}: {controller.View.CatalogDetailText.text}");
                controller.NextCatalogPage();
            }
            Assert.That(controller.View.CatalogDetailText.text, Is.EqualTo(firstCatalogPage));
            controller.CloseCatalog();
            yield return PlayModeBoot.Wait(controller);
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.DifficultyPageIndex, Is.Zero, "opens on the hardest unlocked difficulty");
            Assert.That(controller.View.DifficultyStartButton.interactable, Is.True);
            Assert.That(controller.View.DifficultyRows, Has.Length.EqualTo(6));
            string easyDetail = controller.View.DifficultyDetailText.text;
            Assert.That(easyDetail, Does.Contain("플레이"));
            Assert.That(easyDetail, Does.Contain("클리어 시 최고 체력"));
            Assert.That(easyDetail, Does.Contain("버텨야 하는 시간"));
            Assert.That(controller.View.DifficultyRowNames[1].text, Does.Contain("잠김"));
            controller.PickDifficulty(1);
            Assert.That(controller.DifficultyPageIndex, Is.EqualTo(1), "a locked difficulty can be looked at");
            Assert.That(controller.View.DifficultyStartButton.interactable, Is.False);
            Assert.That(controller.View.DifficultyDetailText.text, Does.Contain("열립니다"));
            controller.PickDifficulty(0);
            Assert.That(controller.View.DifficultyStartButton.interactable, Is.True);
            controller.SelectDifficulty(1);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.DifficultySelect));
            controller.SelectDifficulty(0);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.LoadedContentScene, Is.EqualTo(GameController.GameScenePath));
            Assert.That(controller.View.InstructionOverlay.GetComponent<ImageWithRoundedCorners>(), Is.Not.Null);
            AssertBundledFont(controller.View.Root);
            string[] sessionHudText = controller.View.SessionScreen.GetComponentsInChildren<TMP_Text>(true)
                .Select(text => text.text)
                .Where(text => !string.IsNullOrEmpty(text))
                .ToArray();
            Assert.That(sessionHudText.Any(text => text.IndexOf("SEED", System.StringComparison.OrdinalIgnoreCase) >= 0), Is.False);
            Assert.That(controller.View.InstructionKeyText.text, Is.Not.Empty);
            Assert.That(controller.View.InstructionKeyText.text.ToUpperInvariant(), Does.Not.Contain("SPACE"));
            Assert.That(controller.View.InstructionKeyText.text, Is.Not.EqualTo("0"));
            Assert.That(RuntimeFontProvider.SupportsText(controller.View.InstructionText.text, out uint instructionMissingUnicode), Is.True,
                $"Instruction is missing U+{instructionMissingUnicode:X4}: {controller.View.InstructionText.text}");

            yield return CompleteRun(controller, 10.1f, 15.1f, 20.1f, 10.1f);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Success));
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(1));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(1));
            Assert.That(controller.View.RetryButton, Is.Not.Null);
            Assert.That(controller.View.RetryButton.gameObject.activeSelf, Is.True);
            Assert.That(controller.View.NewCombinationButton, Is.Null);
            int previousSeed = controller.CurrentSeed;
            controller.Retry();
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(2));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(1));
            Assert.That(controller.CurrentSeed, Is.EqualTo(previousSeed));
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageIntroduction));
            Assert.That(controller.ActiveDefinitions.Count, Is.EqualTo(4));
            Assert.That(CombinationGenerator.IsValid(controller.ActiveDefinitions), Is.True);

            yield return PlayModeBoot.Unload(controller);
            Assert.That(introMusicAtBoot, Is.True, "Boot should start the intro (symbol) music (needs the LFS audio files).");
        }

        [UnityTest]
        public IEnumerator Boot_IntroHandsOverToTheQuadrantMenuWithTheSymbolMusicTail()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.AccountStore.IsolateInMemory();
            GameAudioService audio = controller.GetComponent<GameAudioService>();

            // Batch runs cannot play the video, so the intro has already handed over; in the editor this skips it (Esc path).
            Assert.That(controller.View.IntroVideoImage, Is.Not.Null);
            controller.CompleteIntro();
            while (controller.Intro.IsFadingOut) yield return null;
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
            Assert.That(controller.View.MainMenuScreen.activeSelf, Is.True);
            Assert.That(controller.View.IntroScreen.activeSelf, Is.False);
            bool tailAtBoot = audio.HiddenMusic != null && audio.CurrentMusic == audio.HiddenMusic && audio.IsIntroTailActive &&
                              !audio.IsMusicLooping && audio.MusicPlaybackTime >= audio.IntroTailStartSeconds - 0.05f;

            // Labels fade in one after another; in hover mode they hide again until a cell is pointed at.
            QuadrantMenu menu = controller.View.MainMenu;
            Assert.That(menu, Is.Not.Null);
            yield return new WaitForSecondsRealtime(menu.FullyRevealedAfter + 0.15f);
            Assert.That(menu.Items.Select(item => item.Label.alpha), Has.All.EqualTo(1f).Within(0.01f));
            menu.LabelReveal = QuadrantLabelReveal.OnHover;
            yield return new WaitForSecondsRealtime(menu.FadeSeconds + 0.15f);
            Assert.That(menu.Items.Select(item => item.Label.alpha), Has.All.EqualTo(0f).Within(0.01f));
            menu.Items[0].OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(menu.FadeSeconds + 0.15f);
            Assert.That(menu.Items[0].Label.alpha, Is.EqualTo(1f).Within(0.01f));
            Assert.That(menu.Items[0].Highlight.alpha, Is.GreaterThan(0f));
            Assert.That(menu.Items[1].Label.alpha, Is.EqualTo(0f).Within(0.01f));
            menu.LabelReveal = QuadrantLabelReveal.OnEnter;

            // Pressing the PLAY cell opens difficulty select; the symbol music is retired for the rest of the run.
            controller.View.StartButton.onClick.Invoke();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.DifficultySelect));
            Assert.That(audio.IsIntroTailActive, Is.False);
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.MainMusic));
            controller.BackFromDifficulty();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(audio.IsIntroTailActive, Is.False);
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.MainMusic));
            controller.View.CatalogButton.onClick.Invoke();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Catalog));

            yield return PlayModeBoot.Unload(controller);
            Assert.That(tailAtBoot, Is.True, "The first main menu plays hidden.wav on from 8.6 s, once (needs the LFS audio files).");
        }

        [UnityTest]
        public IEnumerator Music_UsesSymbolThemeForIntroAndResumesEachStageFromPausedPosition()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.AccountStore.IsolateInMemory();
            GameAudioService audio = controller.GetComponent<GameAudioService>();

            controller.CompleteIntro();
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.HiddenMusic), "The first main menu carries on the intro's symbol music.");
            Assert.That(audio.MusicForDifficulty(controller.Bootstrap.Difficulties.First(value => value.SourceId == 6)), Is.EqualTo(audio.HiddenMusic));

            controller.OpenDifficultySelect();
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.MainMusic));
            yield return PlayModeBoot.Wait(controller);
            controller.SelectDifficulty(0);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(audio.CurrentMusic, Is.EqualTo(audio.VeryEasyMusic));

            yield return new WaitForSecondsRealtime(audio.MusicFadeOutSeconds + 0.1f);
            Assert.That(audio.IsMusicPaused, Is.True);
            Assert.That(audio.CurrentMusicVolume, Is.Zero.Within(0.01f));
            float firstPausedTime = audio.MusicPlaybackTime;

            controller.StartCurrentStage();
            Assert.That(audio.IsMusicPaused, Is.False);
            yield return new WaitForSecondsRealtime(audio.MusicFadeInSeconds + 0.1f);
            Assert.That(audio.IsMusicPlaying, Is.True);
            Assert.That(audio.CurrentMusicVolume, Is.EqualTo(audio.TargetMusicVolume).Within(0.01f));
            Assert.That(audio.MusicPlaybackTime, Is.GreaterThanOrEqualTo(firstPausedTime));

            controller.Bootstrap.TickSession(10.1f);
            yield return null;
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageIntroduction));
            yield return new WaitForSecondsRealtime(audio.MusicFadeOutSeconds + 0.1f);
            Assert.That(audio.IsMusicPaused, Is.True);
            float secondPausedTime = audio.MusicPlaybackTime;

            controller.StartCurrentStage();
            yield return new WaitForSecondsRealtime(audio.MusicFadeInSeconds + 0.1f);
            Assert.That(audio.IsMusicPlaying, Is.True);
            Assert.That(audio.MusicPlaybackTime, Is.GreaterThanOrEqualTo(secondPausedTime));

            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesRunAndCanQuitToMainMenu()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);
            try
            {
                controller.CompleteIntro();
                controller.OpenDifficultySelect();
                yield return PlayModeBoot.Wait(controller);
                controller.SelectDifficulty(0);
                yield return PlayModeBoot.Wait(controller);
                controller.StartCurrentStage();
                Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.StageRunning));

                controller.PauseRun();
                Assert.That(controller.IsPaused, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f));
                Assert.That(controller.View.PauseOverlay.activeSelf, Is.True);
                Assert.That(controller.Modules.OfType<Behaviour>().All(module => !module.enabled), Is.True);
                float remaining = controller.Bootstrap.Session.RemainingTime;
                yield return null;
                yield return null;
                Assert.That(controller.Bootstrap.Session.RemainingTime, Is.EqualTo(remaining));

                controller.ResumeRun();
                Assert.That(controller.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                Assert.That(controller.View.PauseOverlay.activeSelf, Is.False);
                Assert.That(controller.Modules.OfType<Behaviour>().All(module => module.enabled), Is.True);

                controller.PauseRun();
                controller.QuitRunToMainMenu();
                yield return PlayModeBoot.Wait(controller);
                Assert.That(controller.IsPaused, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f));
                Assert.That(AudioListener.pause, Is.False);
                Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.MainMenu));
                Assert.That(controller.View.MainMenuScreen.activeSelf, Is.True);
            }
            finally
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                controller.AccountStore.IsolateInMemory();
            }

            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Failure_ShowsSurvivedTimeAndStoresBest()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenDifficultySelect();
            yield return PlayModeBoot.Wait(controller);
            controller.SelectDifficulty(0);
            yield return PlayModeBoot.Wait(controller);
            controller.StartCurrentStage();
            controller.Bootstrap.TickSession(4f);
            controller.Bootstrap.ApplyDamage(10_000f);
            yield return null;

            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Failure));
            Assert.That(controller.View.ResultSummary.text, Does.Contain("4.0초"));
            Assert.That(controller.View.ResultSummary.text, Does.Contain("새 기록!"));
            Assert.That(controller.AccountStore.BestSeconds(1), Is.EqualTo(4f).Within(0.001f));

            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_RunsOneGameWithFixedDamageAndLeavesCountsAlone()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.LoadedContentScene, Is.EqualTo(GameController.GuideScenePath));
            Assert.That(controller.View.Root.GetComponent<UiLayout>(), Is.Not.Null);
            controller.OpenPracticeSetup();
            Assert.That(controller.Practice.IsSetupOpen, Is.True);
            Assert.That(controller.View.PracticeSetupPanel.activeSelf, Is.True);

            controller.StartPractice(1);
            yield return PlayModeBoot.Wait(controller);
            Assert.That(controller.LoadedContentScene, Is.EqualTo(GameController.GameScenePath));
            Assert.That(controller.View.PracticeHealthBar, Is.Not.Null);
            yield return null;
            PracticeController practice = controller.Practice;
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Practice));
            Assert.That(controller.View.PracticeScreen.activeSelf, Is.True);
            Assert.That(practice.IsPlaying, Is.True);
            Assert.That(practice.Definition.FamilyId, Is.EqualTo("dodge"));
            Assert.That(practice.Definition.ControlScheme, Is.EqualTo(MinigameControlScheme.WasdHorizontal));
            Assert.That(practice.Health, Is.EqualTo(100f));

            practice.ApplyDamage(11f);
            practice.ApplyDamage(4f);
            Assert.That(practice.Health, Is.EqualTo(98f), "Every hit costs exactly 1 HP in practice.");

            for (int hit = 0; hit < 98; hit++)
            {
                practice.ApplyDamage(5f);
            }
            Assert.That(practice.IsFinished, Is.True);
            Assert.That(practice.IsPlaying, Is.False);

            controller.RestartPractice();
            Assert.That(practice.IsPlaying, Is.True);
            Assert.That(practice.Health, Is.EqualTo(100f));

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(controller.Bootstrap.AppFlow.CurrentState, Is.EqualTo(AppFlowState.Catalog));
            Assert.That(controller.LoadedContentScene, Is.EqualTo(GameController.GuideScenePath));
            Assert.That(controller.View.PracticeArea == null, Is.True, "GameScene (and the practice board) is unloaded.");
            Assert.That(controller.AccountStore.Plays(1), Is.EqualTo(0));
            Assert.That(controller.AccountStore.Clears(1), Is.EqualTo(0));
            Assert.That(controller.AccountStore.BestSeconds(1), Is.EqualTo(0f));

            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_FlightShowsAWorldStageRenderedIntoThePlayArea()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            int flightPage = -1;
            for (int index = 0; index < controller.Catalog.PageCount; index++)
            {
                if (controller.Catalog.GetFamilyId(index) == "fly") flightPage = index;
            }

            Assert.That(flightPage, Is.GreaterThanOrEqualTo(0), "The catalog lists the flight family.");
            controller.SelectCatalogPage(flightPage);
            controller.OpenPracticeSetup();
            controller.StartPractice(0);
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            PracticeController practice = controller.Practice;
            Assert.That(practice.Definition.FamilyId, Is.EqualTo("fly"));
            WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
            Assert.That(host, Is.Not.Null, "Flight is drawn by a world stage inside the practice area.");
            Camera stageCamera = host.StageCamera;
            Assert.That(stageCamera.enabled, Is.True);
            RenderTexture texture = stageCamera.targetTexture;
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.depth, Is.GreaterThan(0), "The 2D renderer needs a depth buffer on the stage texture.");

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = texture;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixel.ReadPixels(new Rect(texture.width - 6, texture.height - 6, 1, 1), 0, 0);
            RenderTexture.active = previous;
            Assert.That(pixel.GetPixel(0, 0).a, Is.GreaterThan(0.99f), "The sky fills the whole stage.");
            Object.Destroy(pixel);

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(host == null, Is.True, "Leaving practice destroys the stage with the play area.");
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_CatchShowsAFruitWorldStageWithCircleColliders()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            int catchPage = -1;
            for (int index = 0; index < controller.Catalog.PageCount; index++)
            {
                if (controller.Catalog.GetFamilyId(index) == "catch") catchPage = index;
            }

            Assert.That(catchPage, Is.GreaterThanOrEqualTo(0), "The catalog lists the catch family.");
            controller.SelectCatalogPage(catchPage);
            controller.OpenPracticeSetup();
            controller.StartPractice(0);
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            PracticeController practice = controller.Practice;
            Assert.That(practice.Definition.FamilyId, Is.EqualTo("catch"));
            WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
            Assert.That(host, Is.Not.Null, "Catch is drawn by a world stage inside the practice area.");
            Assert.That(host.StageCamera.enabled, Is.True);
            Assert.That(host.StageCamera.targetTexture.depth, Is.GreaterThan(0));
            CatchStageView stage = host.Root.GetComponentInChildren<CatchStageView>();
            Assert.That(stage.Fruits.Length, Is.EqualTo(40));
            Assert.That(stage.CatcherShape, Is.InstanceOf<CircleCollider2D>());

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(host == null, Is.True, "Leaving practice destroys the stage with the play area.");
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_ArcheryShowsAWorldStageWithRoundTargets()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            int archeryPage = -1;
            for (int index = 0; index < controller.Catalog.PageCount; index++)
            {
                if (controller.Catalog.GetFamilyId(index) == "archery") archeryPage = index;
            }

            Assert.That(archeryPage, Is.GreaterThanOrEqualTo(0), "The catalog lists the archery family.");
            controller.SelectCatalogPage(archeryPage);
            controller.OpenPracticeSetup();
            controller.StartPractice(0);
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            PracticeController practice = controller.Practice;
            Assert.That(practice.Definition.FamilyId, Is.EqualTo("archery"));
            WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
            Assert.That(host, Is.Not.Null, "Archery is drawn by a world stage inside the practice area.");
            Assert.That(host.StageCamera.enabled, Is.True);
            Assert.That(host.StageCamera.targetTexture.depth, Is.GreaterThan(0));
            ArcheryStageView stage = host.Root.GetComponentInChildren<ArcheryStageView>();
            Assert.That(stage.BowSprites.Length, Is.EqualTo(4));
            Assert.That(stage.TargetTemplate.GetComponent<Collider2D>(), Is.InstanceOf<CircleCollider2D>());
            ArcheryMinigameModule module = controller.View.PracticeArea.GetComponent<ArcheryMinigameModule>();
            Assert.That(module.ActiveTargetCount, Is.EqualTo(stage.TargetCount));
            Assert.That(module.Score, Is.EqualTo(ArcheryMinigameModule.StartScore));

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(host == null, Is.True, "Leaving practice destroys the stage with the play area.");
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_EverySimpleFamilyShowsAWorldStageWithItsPrefab()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);
            controller.CompleteIntro();

            string[] families = { "dodge", "click", "lane-dodge", "xy-dodge", "jump", "enter" };
            foreach (string familyId in families)
            {
                controller.OpenCatalog();
                yield return PlayModeBoot.Wait(controller);
                int page = -1;
                for (int index = 0; index < controller.Catalog.PageCount; index++)
                {
                    if (controller.Catalog.GetFamilyId(index) == familyId) page = index;
                }

                Assert.That(page, Is.GreaterThanOrEqualTo(0), $"The catalog lists {familyId}.");
                controller.SelectCatalogPage(page);
                controller.OpenPracticeSetup();
                controller.StartPractice(0);
                yield return PlayModeBoot.Wait(controller);
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return new WaitForEndOfFrame();

                Assert.That(controller.Practice.Definition.FamilyId, Is.EqualTo(familyId));
                WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
                Assert.That(host, Is.Not.Null, $"{familyId} is drawn by a world stage inside the practice area.");
                Assert.That(host.StageCamera.enabled, Is.True, familyId);
                Assert.That(host.StageCamera.targetTexture.depth, Is.GreaterThan(0), familyId);
                MinigameStageLayout stage = host.Root.GetComponentInChildren<MinigameStageLayout>();
                Assert.That(stage, Is.Not.Null, $"{familyId} stage");
                Assert.That(stage.GetComponentsInChildren<StageSprite>(false).Length, Is.GreaterThan(0), $"{familyId} shows sprites");
                Assert.That(controller.View.PracticeArea.GetComponent<IMinigameModule>().IsRunning, Is.True, familyId);

                controller.QuitPractice();
                yield return PlayModeBoot.Wait(controller);
                yield return null;
                Assert.That(host == null, Is.True, $"Leaving {familyId} destroys the stage with the play area.");
            }

            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_BalanceShowsAWorldStageWithTheBarAndBall()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            int balancePage = -1;
            for (int index = 0; index < controller.Catalog.PageCount; index++)
            {
                if (controller.Catalog.GetFamilyId(index) == "balance") balancePage = index;
            }

            Assert.That(balancePage, Is.GreaterThanOrEqualTo(0), "The catalog lists the balance family.");
            controller.SelectCatalogPage(balancePage);
            controller.OpenPracticeSetup();
            controller.StartPractice(0);
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            PracticeController practice = controller.Practice;
            Assert.That(practice.Definition.FamilyId, Is.EqualTo("balance"));
            WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
            Assert.That(host, Is.Not.Null, "Balance is drawn by a world stage inside the practice area.");
            Assert.That(host.StageCamera.enabled, Is.True);
            Assert.That(host.StageCamera.targetTexture.depth, Is.GreaterThan(0));
            BalanceStageView stage = host.Root.GetComponentInChildren<BalanceStageView>();
            Assert.That(stage.MotionScale, Is.EqualTo(0.5f));
            BalanceMinigameModule module = controller.View.PracticeArea.GetComponent<BalanceMinigameModule>();
            Assert.That(module.MotionScale, Is.EqualTo(0.5f));

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(host == null, Is.True, "Leaving practice destroys the stage with the play area.");
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        [UnityTest]
        public IEnumerator Practice_ShootShowsAWorldStageWithTheTurretMeteorsAndDefenceLine()
        {
            GameController controller = null;
            yield return PlayModeBoot.Load(value => controller = value);
            controller.ConfigureSeedPolicyForTests(useFixedSeed: true, seed: 1);

            controller.CompleteIntro();
            controller.OpenCatalog();
            yield return PlayModeBoot.Wait(controller);
            int shootPage = -1;
            for (int index = 0; index < controller.Catalog.PageCount; index++)
            {
                if (controller.Catalog.GetFamilyId(index) == "shoot") shootPage = index;
            }

            Assert.That(shootPage, Is.GreaterThanOrEqualTo(0), "The catalog lists the shoot family.");
            controller.SelectCatalogPage(shootPage);
            controller.OpenPracticeSetup();
            controller.StartPractice(0);
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            Assert.That(controller.Practice.Definition.FamilyId, Is.EqualTo("shoot"));
            WorldStageHost host = controller.View.PracticeArea.GetComponentInChildren<WorldStageHost>();
            Assert.That(host, Is.Not.Null, "Shoot is drawn by a world stage inside the practice area.");
            Assert.That(host.StageCamera.enabled, Is.True);
            Assert.That(host.StageCamera.targetTexture.depth, Is.GreaterThan(0));
            ShootStageView stage = host.Root.GetComponentInChildren<ShootStageView>();
            Assert.That(stage, Is.Not.Null, "The shoot stage prefab has its own view component.");
            Assert.That(stage.MeteorSprites.Length, Is.EqualTo(3));
            Assert.That(stage.StarsFar, Is.Not.Null);
            Assert.That(stage.Player.HasArt, Is.True);
            ShootMinigameModule module = controller.View.PracticeArea.GetComponent<ShootMinigameModule>();
            Assert.That(module.IsRunning, Is.True);

            // The sky is seeded with stars on the first frame, and the module keeps the turret on the defence line.
            Assert.That(stage.StarsFar.particleCount, Is.GreaterThan(0));
            Assert.That(stage.Ground.SizePx.x, Is.GreaterThan(0f));

            controller.QuitPractice();
            yield return PlayModeBoot.Wait(controller);
            yield return null;
            Assert.That(host == null, Is.True, "Leaving practice destroys the stage with the play area.");
            controller.AccountStore.IsolateInMemory();
            yield return PlayModeBoot.Unload(controller);
        }

        public static IEnumerator CompleteRun(GameController controller, params float[] stageDurations)
        {
            foreach (float duration in stageDurations)
            {
                controller.StartCurrentStage();
                controller.Bootstrap.TickSession(duration);
                yield return null;
            }
        }

        private static void AssertBundledFont(GameObject root)
        {
            TMP_Text[] runtimeTexts = root.GetComponentsInChildren<TMP_Text>(true);
            Assert.That(runtimeTexts, Is.Not.Empty);
            Assert.That(runtimeTexts.All(text => text.font == RuntimeFontProvider.Font), Is.True);
            foreach (TMP_Text text in runtimeTexts.Where(text => !string.IsNullOrEmpty(text.text)))
            {
                Assert.That(RuntimeFontProvider.SupportsText(text.text, out uint missingUnicode), Is.True,
                    $"{text.name} is missing U+{missingUnicode:X4} in the bundled font: {text.text}");
            }
        }

        private static GameController FindController(Scene scene)
        {
            GameController controller = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<GameController>()).FirstOrDefault(value => value != null);
            Assert.That(controller, Is.Not.Null);
            return controller;
        }

        private sealed class TestMinigameModule : MinigameModuleBase { }
    }
}
