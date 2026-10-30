using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Multitask.Core;
using Multitask.Session;
using Multitask.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Multitask.Validation
{
    [DefaultExecutionOrder(10000)]
    public sealed class GameplaySmokeRunner : MonoBehaviour
    {
        public const string ReportLogPrefix = "[GameplaySmokeReport]";

        private const string ValidationArgument = "--gameplay-smoke";
        private const string OutputArgument = "--validation-output=";
        private const float ControllerTimeoutSeconds = 15f;

        [Serializable]
        public sealed class ValidationReport
        {
            public string phase = "gameplay-smoke";
            public string platform;
            public string unityVersion;
            public string timestampUtc;
            public bool passed;
            public int textCount;
            public int spriteImageCount;
            public float minimumSpriteWidth;
            public float minimumSpriteHeight;
            public string[] errors;
            public string[] warnings;
            public string[] manualChecks;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallWhenRequested()
        {
            if (!IsRequested())
            {
                return;
            }

            var root = new GameObject("GameplaySmokeRunner");
            DontDestroyOnLoad(root);
            root.AddComponent<GameplaySmokeRunner>();
        }

        public static bool IsRequested()
        {
            if (Environment.GetCommandLineArgs().Any(argument => string.Equals(argument, ValidationArgument, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            return Application.platform == RuntimePlatform.WebGLPlayer &&
                   Application.absoluteURL.IndexOf("gameplay-smoke=1", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static IEnumerator WaitForScene(GameController controller)
        {
            float started = Time.realtimeSinceStartup;
            yield return null;
            while (controller.IsSceneLoading && Time.realtimeSinceStartup - started < 30f)
            {
                yield return null;
            }
        }

        private IEnumerator Start()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            string outputDirectory = ResolveOutputDirectory();
            float startedAt = Time.realtimeSinceStartup;
            GameController controller = null;

            while (controller == null && Time.realtimeSinceStartup - startedAt < ControllerTimeoutSeconds)
            {
                controller = FindFirstObjectByType<GameController>();
                yield return null;
            }

            if (controller == null)
            {
                errors.Add("GameController was not found before the validation timeout.");
                Finish(CreateReport(errors, warnings), outputDirectory);
                yield break;
            }

            // Boot opens the intro in TitleScene; leave it like a player pressing Esc, then wait for each scene swap.
            yield return WaitForScene(controller);
            controller.CompleteIntro();
            yield return WaitForScene(controller);
            yield return new WaitForEndOfFrame();
            ValidateTexts(controller, errors);
            CaptureNow(outputDirectory, "01-main-menu.png");

            controller.OpenCatalog();
            yield return WaitForScene(controller);
            for (int page = 0; page < 11; page++)
            {
                ValidateTexts(controller, errors);
                controller.NextCatalogPage();
            }
            controller.CloseCatalog();
            yield return WaitForScene(controller);
            controller.OpenDifficultySelect();
            yield return new WaitForEndOfFrame();
            CaptureNow(outputDirectory, "02-difficulty.png");
            controller.SelectDifficulty(0);
            yield return WaitForScene(controller);
            yield return new WaitForEndOfFrame();
            ValidateTexts(controller, errors);
            CaptureNow(outputDirectory, "03-session-introduction.png");

            TMP_Text[] sessionTexts = controller.View.SessionScreen.GetComponentsInChildren<TMP_Text>(true);
            if (sessionTexts.Any(text => text.text.IndexOf("SEED", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                errors.Add("Session HUD exposes SEED text.");
            }
            if (sessionTexts.Any(text => text.text.Contains("1203")))
            {
                errors.Add("Session HUD exposes the FINAL code before success.");
            }

            Image[] spriteImages = controller.View.SessionScreen.GetComponentsInChildren<Image>(true)
                .Where(image => image.sprite != null)
                .ToArray();
            if (spriteImages.Length < RunSession.RequiredSlotCount)
            {
                errors.Add($"Expected at least {RunSession.RequiredSlotCount} visible Sprite images, found {spriteImages.Length}.");
            }

            float minimumWidth = spriteImages.Length == 0 ? 0f : spriteImages.Min(image => image.rectTransform.rect.width);
            float minimumHeight = spriteImages.Length == 0 ? 0f : spriteImages.Min(image => image.rectTransform.rect.height);
            if (spriteImages.Any(image => image.rectTransform.rect.width <= 2f || image.rectTransform.rect.height <= 2f))
            {
                errors.Add("A Sprite image occupies two UI units or fewer.");
            }

            for (int stage = 0; stage < RunSession.RequiredSlotCount; stage++)
            {
                controller.StartCurrentStage();
                yield return null;
                int activeGameCount = controller.Bootstrap.Session.ActiveGameCount;
                float duration = controller.Bootstrap.Session.DurationForActiveGameCount(activeGameCount);
                controller.Bootstrap.TickSession(duration + 0.1f);
                yield return null;
            }

            if (controller.Bootstrap.AppFlow.CurrentState != AppFlowState.Success)
            {
                errors.Add($"Accelerated four-stage run ended in {controller.Bootstrap.AppFlow.CurrentState} instead of Success.");
            }

            yield return new WaitForEndOfFrame();
            CaptureNow(outputDirectory, "04-result.png");

            ValidationReport report = CreateReport(errors, warnings);
            report.textCount = controller.View.Root.GetComponentsInChildren<TMP_Text>(true).Length;
            report.spriteImageCount = spriteImages.Length;
            report.minimumSpriteWidth = minimumWidth;
            report.minimumSpriteHeight = minimumHeight;
            Finish(report, outputDirectory);
        }

        private static void ValidateTexts(GameController controller, ICollection<string> errors)
        {
            TMP_FontAsset expectedFont = RuntimeFontProvider.Font;
            if (expectedFont == null)
            {
                errors.Add($"Bundled TMP font is missing from Resources/{RuntimeFontProvider.ResourcePath}.");
                return;
            }

            Shader fontShader = expectedFont.material != null ? expectedFont.material.shader : null;
            if (fontShader == null || fontShader.name == "Hidden/InternalErrorShader" || !fontShader.isSupported)
            {
                errors.Add($"Bundled TMP font shader is missing or unsupported: {fontShader?.name ?? "null"}.");
            }

            foreach (TMP_Text text in controller.View.Root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font != expectedFont)
                {
                    errors.Add($"{text.name} does not use the bundled TMP font.");
                }
                if (!RuntimeFontProvider.SupportsText(text.text, out uint missingUnicode))
                {
                    errors.Add($"{text.name} is missing U+{missingUnicode:X4}: {text.text}");
                }
            }

            TMP_Text[] logoLines = controller.View.IntroScreen.GetComponentsInChildren<TMP_Text>(true)
                .Where(text => text.name == "LogoMulti" || text.name == "LogoTask")
                .ToArray();
            if (logoLines.Length != 2 || logoLines.Any(text => text.text.Contains("\n")))
            {
                errors.Add("Intro logo must use two independent single-line TMP elements.");
            }
        }

        private static ValidationReport CreateReport(List<string> errors, List<string> warnings)
        {
            return new ValidationReport
            {
                platform = Application.platform.ToString(),
                unityVersion = Application.unityVersion,
                timestampUtc = DateTime.UtcNow.ToString("O"),
                passed = errors.Count == 0,
                errors = errors.ToArray(),
                warnings = warnings.ToArray(),
                manualChecks = new[]
                {
                    "Use a physical keyboard once on a release candidate to confirm RIGHT SHIFT and simultaneous key rollover.",
                    "Confirm gameplay feel and visual parity during the final user acceptance session."
                }
            };
        }

        private static string ResolveOutputDirectory()
        {
            string argument = Environment.GetCommandLineArgs()
                .FirstOrDefault(value => value.StartsWith(OutputArgument, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(argument))
            {
                return Path.GetFullPath(argument.Substring(OutputArgument.Length).Trim('"'));
            }

            return Path.Combine(Application.persistentDataPath, "GameplaySmoke");
        }

        private static void CaptureNow(string outputDirectory, string fileName)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                return;
            }

            Directory.CreateDirectory(outputDirectory);
            Texture2D screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(outputDirectory, fileName), screenshot.EncodeToPNG());
            Destroy(screenshot);
        }

        private static void Finish(ValidationReport report, string outputDirectory)
        {
            string json = JsonUtility.ToJson(report, true);
            Debug.Log($"{ReportLogPrefix}{json}");

            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                Directory.CreateDirectory(outputDirectory);
                File.WriteAllText(Path.Combine(outputDirectory, "gameplay-smoke.json"), json);
                Application.Quit(report.passed ? 0 : 2);
            }
        }
    }
}
