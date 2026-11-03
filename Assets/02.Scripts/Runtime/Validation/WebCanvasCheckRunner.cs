using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Multitask.Core;
using Multitask.Progress;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Validation
{
    [DefaultExecutionOrder(10000)]
    public sealed class WebCanvasCheckRunner : MonoBehaviour
    {
        public const string ReportLogPrefix = "[WebCanvasCheckReport]";

        [Serializable]
        public sealed class ValidationReport
        {
            public string phase = "web-canvas-check";
            public string platform;
            public string unityVersion;
            public string timestampUtc;
            public bool passed;
            public bool screenControlsSupported;
            public bool fullscreenButtonActive;
            public bool resolutionButtonActive;
            public bool settingsKoreanVisible;
            public int screenWidth;
            public int screenHeight;
            public string[] sceneSteps;
            public float slowestSceneSeconds;
            public string[] errors;
        }

        /// <summary>Active by itself and in its row; the page it sits on may be hidden because another page is selected.</summary>
        private static bool IsShownOnItsPage(Button button)
        {
            Transform row = button.transform.parent;
            return button.gameObject.activeSelf && (row == null || row.gameObject.activeSelf);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallWhenRequested()
        {
            if (!IsRequested())
            {
                return;
            }

            var root = new GameObject("WebCanvasCheckRunner");
            DontDestroyOnLoad(root);
            root.AddComponent<WebCanvasCheckRunner>();
        }

        public static bool IsRequested()
        {
            return Application.platform == RuntimePlatform.WebGLPlayer &&
                   Application.absoluteURL.IndexOf("web-canvas-check=1", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private IEnumerator Start()
        {
            var errors = new List<string>();
            float startedAt = Time.realtimeSinceStartup;
            GameController controller = null;
            while (controller == null && Time.realtimeSinceStartup - startedAt < 20f)
            {
                controller = FindFirstObjectByType<GameController>();
                yield return null;
            }

            if (controller == null)
            {
                errors.Add("GameController was not found.");
                Finish(CreateReport(controller, errors));
                yield break;
            }

            while (controller.Bootstrap.AppFlow.CurrentState == AppFlowState.Boot &&
                   Time.realtimeSinceStartup - startedAt < 20f)
            {
                yield return null;
            }

            if (controller.Bootstrap.AppFlow.CurrentState == AppFlowState.Intro)
            {
                controller.CompleteIntro();
            }

            yield return WaitForScene(controller, GameController.TitleScenePath, "boot -> title", errors);
            controller.OpenSettings();
            yield return WaitForScene(controller, GameController.SettingScenePath, "title -> settings", errors);
            if (controller.Bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                errors.Add($"Settings did not open; AppFlow is {controller.Bootstrap.AppFlow.CurrentState}.");
            }

            UiView view = controller.View;
            bool fullscreenActive = view.FullscreenToggleButton != null &&
                                    IsShownOnItsPage(view.FullscreenToggleButton);
            bool resolutionActive = view.ResolutionButton != null &&
                                    IsShownOnItsPage(view.ResolutionButton);
            if (fullscreenActive)
            {
                errors.Add("Fullscreen toggle is visible on WebGL.");
            }

            if (resolutionActive)
            {
                errors.Add("Resolution button is visible on WebGL.");
            }

            if (GameSettingsService.ScreenControlsSupported)
            {
                errors.Add("ScreenControlsSupported is true inside a WebGL player.");
            }

            TMP_Text[] texts = view.SettingsScreen.GetComponentsInChildren<TMP_Text>(true);
            bool korean = texts.Any(text => text != null &&
                                            (text.text.Contains("소리") || text.text.Contains("설정")));
            if (!korean)
            {
                errors.Add("Settings screen does not show Korean section or title text.");
            }

            GameSettingsService settings = controller.GetComponent<GameSettingsService>();
            if (settings == null)
            {
                errors.Add("GameSettingsService is missing.");
            }
            else
            {
                settings.CycleResolution();
                yield return new WaitForEndOfFrame();
                PlayerAccountState imported = PlayerAccountState.CreateDefault();
                imported.resolutionIndex = 2;
                imported.fullscreen = true;
                settings.ApplyFrom(imported);
                yield return new WaitForEndOfFrame();
            }

            // Scene split round trip: every content scene must load additively and bind on the web too.
            controller.CloseSettings();
            yield return WaitForScene(controller, GameController.TitleScenePath, "settings -> title", errors);
            controller.OpenCatalog();
            yield return WaitForScene(controller, GameController.GuideScenePath, "title -> guide", errors);
            controller.CloseCatalog();
            yield return WaitForScene(controller, GameController.TitleScenePath, "guide -> title", errors);
            controller.OpenDifficultySelect();
            controller.SelectDifficulty(0);
            yield return WaitForScene(controller, GameController.GameScenePath, "title -> game", errors);
            if (controller.Bootstrap.AppFlow.CurrentState != AppFlowState.StageIntroduction)
            {
                errors.Add($"Session did not start after loading GameScene; AppFlow is {controller.Bootstrap.AppFlow.CurrentState}.");
            }

            if (controller.Modules.Count != 4)
            {
                errors.Add($"GameScene built {controller.Modules.Count} minigames instead of 4.");
            }

            controller.ReturnToMainMenu();
            yield return WaitForScene(controller, GameController.TitleScenePath, "game -> title", errors);
            if (controller.View.MainMenuScreen == null || !controller.View.MainMenuScreen.activeInHierarchy)
            {
                errors.Add("Main menu is not visible after returning from GameScene.");
            }

            Finish(CreateReport(controller, errors, korean));
        }

        private readonly List<string> sceneSteps = new();
        private float slowestSceneSeconds;

        private IEnumerator WaitForScene(GameController controller, string scenePath, string step, List<string> errors)
        {
            float started = Time.realtimeSinceStartup;
            yield return null;
            while (controller.IsSceneLoading && Time.realtimeSinceStartup - started < 30f)
            {
                yield return null;
            }

            float seconds = Time.realtimeSinceStartup - started;
            slowestSceneSeconds = Mathf.Max(slowestSceneSeconds, seconds);
            sceneSteps.Add($"{step} {seconds:0.00}s");
            if (controller.IsSceneLoading || controller.LoadedContentScene != scenePath)
            {
                errors.Add($"{step}: expected {scenePath}, loaded {controller.LoadedContentScene} (loading={controller.IsSceneLoading}).");
            }
        }

        private ValidationReport CreateReport(GameController controller, List<string> errors, bool korean = false)
        {
            UiView view = controller != null ? controller.View : null;
            return new ValidationReport
            {
                platform = Application.platform.ToString(),
                unityVersion = Application.unityVersion,
                timestampUtc = DateTime.UtcNow.ToString("o"),
                passed = errors.Count == 0,
                screenControlsSupported = GameSettingsService.ScreenControlsSupported,
                fullscreenButtonActive = view?.FullscreenToggleButton != null &&
                                         view.FullscreenToggleButton.gameObject.activeSelf,
                resolutionButtonActive = view?.ResolutionButton != null &&
                                         view.ResolutionButton.gameObject.activeSelf,
                settingsKoreanVisible = korean,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                sceneSteps = sceneSteps.ToArray(),
                slowestSceneSeconds = slowestSceneSeconds,
                errors = errors.ToArray()
            };
        }

        private static void Finish(ValidationReport report)
        {
            Debug.Log($"{ReportLogPrefix}{JsonUtility.ToJson(report, false)}");
        }
    }
}
