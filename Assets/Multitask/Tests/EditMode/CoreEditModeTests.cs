using System;
using System.Collections.Generic;
using System.Linq;
using Multitask.Compatibility;
using Multitask.Core;
using Multitask.Data;
using Multitask.Editor;
using Multitask.Events;
using Multitask.Pooling;
using Multitask.Session;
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
    }
}
