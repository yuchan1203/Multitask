using System;
using System.Collections;
using System.Linq;
using Multitask.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Multitask.Tests.PlayMode
{
    /// <summary>Loads BootScene next to the test runner and waits for the content scene swaps it starts.</summary>
    public static class PlayModeBoot
    {
        // Real time, not frames: headless CI runs uncapped, so a frame budget expires before an async scene load ends.
        private const float TimeoutSeconds = 60f;

        private static readonly string[] GameScenes =
        {
            GameController.BootScenePath,
            GameController.TitleScenePath,
            GameController.GuideScenePath,
            GameController.SettingScenePath,
            GameController.GameScenePath
        };

        public static IEnumerator Load(Action<GameController> received)
        {
            // A test that failed half-way leaves its scenes loaded; start every test from a clean slate.
            foreach (string path in GameScenes)
            {
                Scene leftover = SceneManager.GetSceneByPath(path);
                if (leftover.isLoaded) yield return SceneManager.UnloadSceneAsync(leftover);
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync(GameController.BootScenePath, LoadSceneMode.Additive);
            yield return null;
            Scene boot = SceneManager.GetSceneByPath(GameController.BootScenePath);
            GameController controller = boot.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<GameController>())
                .First(value => value != null);
            yield return Wait(controller);
            Assert.That(controller.LoadedContentScene, Is.EqualTo(GameController.TitleScenePath));
            received(controller);
        }

        /// <summary>Waits until the controller has finished loading the content scene for the last screen change.</summary>
        public static IEnumerator Wait(GameController controller)
        {
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (controller.IsSceneLoading && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(controller.IsSceneLoading, Is.False, "Content scene did not finish loading.");
        }

        public static IEnumerator Unload(GameController controller)
        {
            if (controller == null)
            {
                yield break;
            }

            yield return Wait(controller);
            string content = controller.LoadedContentScene;
            yield return SceneManager.UnloadSceneAsync(controller.gameObject.scene);
            float deadline = Time.realtimeSinceStartup + TimeoutSeconds;
            while (!string.IsNullOrEmpty(content) && SceneManager.GetSceneByPath(content).isLoaded && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
