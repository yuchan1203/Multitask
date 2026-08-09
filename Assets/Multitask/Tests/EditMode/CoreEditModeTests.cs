using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Compatibility;
using Multitask.Core;
using Multitask.Data;
using Multitask.Editor;
using Multitask.Events;
using Multitask.Gameplay;
using Multitask.Pooling;
using Multitask.Session;
using Multitask.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Multitask.Tests.EditMode
{
    public sealed class CoreEditModeTests
    {
        private readonly List<UnityEngine.Object> cleanup = new();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object item in cleanup)
            {
                if (item != null)
                {
                    UnityEngine.Object.DestroyImmediate(item);
                }
            }
            cleanup.Clear();
        }

        [Test]
        public void AppFlow_RejectsInvalidTransition()
        {
            var root = Track(new GameObject("AppFlowTest"));
            AppFlowController flow = root.AddComponent<AppFlowController>();

            Assert.That(flow.TryTransition(AppFlowState.FullRun), Is.False);
            Assert.That(flow.CurrentState, Is.EqualTo(AppFlowState.Boot));
            Assert.That(flow.TryTransition(AppFlowState.Intro), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.MainMenu), Is.True);
            Assert.That(flow.TryTransition(AppFlowState.DifficultySelect), Is.True);
        }

        [Test]
        public void RunSession_CompletesAndFailsThroughTypedEvents()
        {
            var eventBus = new GameEventBus();
            var session = new RunSession(eventBus);
            DifficultyDefinition difficulty = CreateDifficulty(10f, 2f);
            List<MinigameDefinition> definitions = CreateDefinitions();
            int successCount = 0;
            int failureCount = 0;
            using IDisposable success = eventBus.Subscribe(GameEventType.SessionSucceeded, _ => successCount++);
            using IDisposable failure = eventBus.Subscribe(GameEventType.SessionFailed, _ => failureCount++);

            session.Configure(difficulty, definitions);
            session.BeginFullRun();
            session.Tick(2.1f);
            Assert.That(session.Phase, Is.EqualTo(RunPhase.Succeeded));
            Assert.That(successCount, Is.EqualTo(1));

            session.Reset();
            session.BeginTrainingSlot(0);
            session.ApplyDamage(10f);
            Assert.That(session.Phase, Is.EqualTo(RunPhase.Failed));
            Assert.That(failureCount, Is.EqualTo(1));
        }

        [Test]
        public void ScratchCoordinates_ConvertPositionAndTopOriginPivot()
        {
            var adapter = new ScratchCoordinateAdapter(0.01f);

            AssertVector2(adapter.ToWorld(new Vector2(240f, 180f)), new Vector2(2.4f, 1.8f));
            AssertVector2(adapter.ToViewport(new Vector2(-240f, -180f)), Vector2.zero);
            AssertVector2(adapter.ToViewport(new Vector2(240f, 180f)), Vector2.one);
            AssertVector2(adapter.CostumePivot(100f, 50f, 25f, 10f), new Vector2(0.25f, 0.8f));
        }

        [Test]
        public void PoolService_ReusesReturnedInstance()
        {
            var root = Track(new GameObject("PoolServiceTest"));
            PoolService pool = root.AddComponent<PoolService>();
            var prefab = Track(new GameObject("PoolPrefab"));

            GameObject first = pool.Rent(prefab);
            Assert.That(pool.Return(first), Is.True);
            GameObject second = pool.Rent(prefab);

            Assert.That(second, Is.SameAs(first));
            Assert.That(second.activeSelf, Is.True);
            Assert.That(pool.Return(second), Is.True);
        }

        [Test]
        public void GeneratedM2Assets_HaveExpectedCountsAndSceneWiring()
        {
            string[] difficultyGuids = AssetDatabase.FindAssets("t:DifficultyDefinition", new[] { M2ProjectSetup.DifficultyFolder });
            string[] minigameGuids = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { M2ProjectSetup.MinigameFolder });
            Assert.That(difficultyGuids.Length, Is.EqualTo(6));
            Assert.That(minigameGuids.Length, Is.EqualTo(11));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(M2ProjectSetup.CoreScenePath), Is.Not.Null);

            Scene scene = EditorSceneManager.OpenScene(M2ProjectSetup.CoreScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject core = scene.GetRootGameObjects().Single(gameObject => gameObject.name == "MultitaskCore");
                Bootstrap.MultitaskBootstrap bootstrap = core.GetComponent<Bootstrap.MultitaskBootstrap>();
                Assert.That(bootstrap, Is.Not.Null);
                Assert.That(bootstrap.Difficulties.Count, Is.EqualTo(6));
                Assert.That(bootstrap.Minigames.Count, Is.EqualTo(11));
                Assert.That(core.GetComponent<AppFlowController>(), Is.Not.Null);
                Assert.That(core.GetComponent<Pooling.PoolService>(), Is.Not.Null);
                Input.InputRouter input = core.GetComponent<Input.InputRouter>();
                Assert.That(input, Is.Not.Null);
                Assert.That(input.Actions, Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void M3GameplayModels_AreFrameRateIndependentAndPreserveSourceDamageCadence()
        {
            float at30 = SimulateDodgeMovement(30);
            float at60 = SimulateDodgeMovement(60);
            float at120 = SimulateDodgeMovement(120);
            Assert.That(Mathf.Abs(at30 - at60), Is.LessThan(8f));
            Assert.That(Mathf.Abs(at60 - at120), Is.LessThan(8f));

            var gauge = new ClickGaugeModel();
            Assert.That(gauge.Step(1f, false), Is.False);
            Assert.That(gauge.Current, Is.EqualTo(76f).Within(0.001f));
            Assert.That(gauge.Step(0f, true), Is.False);
            Assert.That(gauge.Current, Is.EqualTo(86f).Within(0.001f));
            Assert.That(gauge.Step(4f, false), Is.True);
            Assert.That(gauge.Current, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void GeneratedM3Assets_HavePlayableVariantsAudioAndSceneWiring()
        {
            string[] variantGuids = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { M3ProjectSetup.VariantFolder });
            Assert.That(variantGuids.Length, Is.EqualTo(4));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(M3ProjectSetup.ScenePath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M3ProjectSetup.AudioFolder}/dodge-projectile.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M3ProjectSetup.AudioFolder}/dodge-heavy.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M3ProjectSetup.AudioFolder}/dodge-hit.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadMainAssetAtPath($"{M3ProjectSetup.ReferenceFolder}/dodge-player.svg"), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == M3ProjectSetup.ScenePath), Is.True);

            Scene scene = EditorSceneManager.OpenScene(M3ProjectSetup.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject core = scene.GetRootGameObjects().Single(gameObject => gameObject.name == "MultitaskCore");
                M3GameController controller = core.GetComponent<M3GameController>();
                Assert.That(controller, Is.Not.Null);
                Assert.That(controller.Difficulties.Count, Is.EqualTo(6));
                Assert.That(controller.VerticalSliceDefinitions.Count, Is.EqualTo(4));
                Assert.That(controller.ImportedSourceSpriteCount, Is.EqualTo(4));
                Audio.GameAudioService audio = core.GetComponent<Audio.GameAudioService>();
                Assert.That(audio, Is.Not.Null);
                Assert.That(audio.ProjectileClip, Is.Not.Null);
                Assert.That(audio.HeavyProjectileClip, Is.Not.Null);
                Assert.That(audio.HitClip, Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void M4MovementModels_ClampGridAndRemainFrameRateIndependent()
        {
            var lanes = new LaneGridModel();
            Assert.That(lanes.CurrentLane, Is.EqualTo(2));
            for (int index = 0; index < 10; index++) lanes.Move(-1);
            Assert.That(lanes.CurrentLane, Is.EqualTo(0));
            for (int index = 0; index < 10; index++) lanes.Move(1);
            Assert.That(lanes.CurrentLane, Is.EqualTo(4));

            var grid = new GridMovementModel();
            for (int index = 0; index < 10; index++) grid.Move(Vector2Int.one);
            Assert.That(grid.Cell, Is.EqualTo(new Vector2Int(2, 2)));

            float flightAt30 = SimulateFlight(30);
            float flightAt120 = SimulateFlight(120);
            Assert.That(Mathf.Abs(flightAt30 - flightAt120), Is.LessThan(12f));

            var jump = new JumpMotionModel();
            Assert.That(jump.Step(1f / 60f, true), Is.GreaterThan(0f));
            for (int frame = 0; frame < 180; frame++) jump.Step(1f / 60f, false);
            Assert.That(jump.Height, Is.Zero.Within(0.001f));
            Assert.That(jump.IsGrounded, Is.True);
        }

        [Test]
        public void GeneratedM4Assets_HaveMovementVariantsReferencesAndSceneWiring()
        {
            string[] variantGuids = AssetDatabase.FindAssets("t:MinigameDefinition", new[] { M4ProjectSetup.VariantFolder });
            Assert.That(variantGuids.Length, Is.EqualTo(4));
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(M4ProjectSetup.ScenePath), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M4ProjectSetup.AudioFolder}/move.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M4ProjectSetup.AudioFolder}/spawn.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AudioClip>($"{M4ProjectSetup.AudioFolder}/hit.wav"), Is.Not.Null);
            Assert.That(AssetDatabase.FindAssets("t:Sprite", new[] { M4ProjectSetup.ReferenceFolder }).Length, Is.EqualTo(8));
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == M4ProjectSetup.ScenePath), Is.True);

            Scene scene = EditorSceneManager.OpenScene(M4ProjectSetup.ScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject core = scene.GetRootGameObjects().Single(gameObject => gameObject.name == "MultitaskCore");
                M3GameController controller = core.GetComponent<M3GameController>();
                Assert.That(controller, Is.Not.Null);
                Assert.That(controller.Difficulties.Count, Is.EqualTo(6));
                Assert.That(controller.VerticalSliceDefinitions.Count, Is.EqualTo(4));
                Assert.That(controller.ImportedMovementSpriteCount, Is.EqualTo(8));
                Assert.That(controller.MilestoneLabel, Is.EqualTo("M4 MOVEMENT WAVE"));
                Audio.GameAudioService audio = core.GetComponent<Audio.GameAudioService>();
                Assert.That(audio.MovementClip, Is.Not.Null);
                Assert.That(audio.SpawnClip, Is.Not.Null);
                Assert.That(audio.HitClip, Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private DifficultyDefinition CreateDifficulty(float health, float seconds)
        {
            DifficultyDefinition difficulty = Track(ScriptableObject.CreateInstance<DifficultyDefinition>());
            difficulty.Configure(3, "Test", health, seconds);
            return difficulty;
        }

        private List<MinigameDefinition> CreateDefinitions()
        {
            return Enumerable.Range(0, RunSession.RequiredSlotCount).Select(index =>
            {
                MinigameDefinition definition = Track(ScriptableObject.CreateInstance<MinigameDefinition>());
                definition.Configure($"test-{index}", $"Test {index}");
                return definition;
            }).ToList();
        }

        private T Track<T>(T item) where T : UnityEngine.Object
        {
            cleanup.Add(item);
            return item;
        }

        private static void AssertVector2(Vector2 actual, Vector2 expected)
        {
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(0.0001f));
        }

        private static float SimulateDodgeMovement(int framesPerSecond)
        {
            var model = new DodgeMovementModel();
            float position = 0f;
            float deltaTime = 1f / framesPerSecond;
            for (int frame = 0; frame < framesPerSecond; frame++)
            {
                position = model.Step(position, 1f, deltaTime, -1000f, 1000f);
            }
            return position;
        }

        private static float SimulateFlight(int framesPerSecond)
        {
            var model = new FlightMotionModel();
            model.Reset();
            float deltaTime = 1f / framesPerSecond;
            bool ignored;
            for (int frame = 0; frame < framesPerSecond; frame++)
            {
                model.Step(deltaTime, frame == 0, -1000f, 1000f, out ignored);
            }
            return model.Position;
        }
    }
}
