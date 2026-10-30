using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Multitask.Editor
{
    public static class SmokeTestBuild
    {
        public const string ValidationDefine = "MULTITASK_VALIDATION";
        private const string OutputArgument = "--validation-build-output=";

        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, true);
        }

        public static void BuildWebGl()
        {
            Build(BuildTarget.WebGL, false);
        }

        private static void Build(BuildTarget target, bool executableOutput)
        {
            string output = ResolveOutput();
            string directory = executableOutput ? Path.GetDirectoryName(output) : output;
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new InvalidOperationException("The validation build output directory is invalid.");
            }
            Directory.CreateDirectory(directory);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled build scenes were found.");
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = target,
                options = BuildOptions.Development,
                // Multitask.Validation (smoke runner, verifiers) is only compiled into builds with this define.
                extraScriptingDefines = new[] { ValidationDefine }
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;
            UnityEngine.Debug.Log($"[SmokeTestBuild] target={target} result={report.summary.result} output={output}");
            EditorApplication.Exit(succeeded ? 0 : 2);
        }

        private static string ResolveOutput()
        {
            string argument = Environment.GetCommandLineArgs()
                .FirstOrDefault(value => value.StartsWith(OutputArgument, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrWhiteSpace(argument))
            {
                throw new ArgumentException($"Missing {OutputArgument}<path> command line argument.");
            }
            return Path.GetFullPath(argument.Substring(OutputArgument.Length).Trim('"'));
        }
    }
}
