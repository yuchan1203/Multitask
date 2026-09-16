using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Multitask.Core;
using Multitask.Progress;
using Multitask.UI;
using TMPro;
using UnityEngine;

namespace Multitask.Validation
{
    [DefaultExecutionOrder(10000)]
    public sealed class Phase8ValidationRunner : MonoBehaviour
    {
        public const string ReportLogPrefix = "[Phase8ValidationReport]";

        [Serializable]
        public sealed class ValidationReport
        {
            public string phase = "Phase 8";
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
            public string[] errors;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallWhenRequested()
        {
            if (!IsRequested())
            {
                return;
            }

            var root = new GameObject("Phase8ValidationRunner");
            DontDestroyOnLoad(root);
            root.AddComponent<Phase8ValidationRunner>();
        }

        public static bool IsRequested()
        {
            return Application.platform == RuntimePlatform.WebGLPlayer &&
                   Application.absoluteURL.IndexOf("phase8-validation=1", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private IEnumerator Start()
        {
            var errors = new List<string>();
            float startedAt = Time.realtimeSinceStartup;
            M3GameController controller = null;
            while (controller == null && Time.realtimeSinceStartup - startedAt < 20f)
            {
                controller = FindFirstObjectByType<M3GameController>();
                yield return null;
            }

            if (controller == null)
            {
                errors.Add("M3GameController was not found.");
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

            yield return new WaitForEndOfFrame();
            controller.OpenSettings();
            yield return new WaitForEndOfFrame();
            if (controller.Bootstrap.AppFlow.CurrentState != AppFlowState.Settings)
            {
                errors.Add($"Settings did not open; AppFlow is {controller.Bootstrap.AppFlow.CurrentState}.");
            }

            M3UiView view = controller.View;
            bool fullscreenActive = view.FullscreenToggleButton != null &&
                                    view.FullscreenToggleButton.gameObject.activeSelf;
            bool resolutionActive = view.ResolutionButton != null &&
                                    view.ResolutionButton.gameObject.activeSelf;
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

            Finish(CreateReport(controller, errors, korean));
        }

        private static ValidationReport CreateReport(M3GameController controller, List<string> errors, bool korean = false)
        {
            M3UiView view = controller != null ? controller.View : null;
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
                errors = errors.ToArray()
            };
        }

        private static void Finish(ValidationReport report)
        {
            Debug.Log($"{ReportLogPrefix}{JsonUtility.ToJson(report, false)}");
        }
    }
}
