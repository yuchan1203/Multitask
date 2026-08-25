using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Multitask.Editor
{
    public static class Phase8ValidationBuild
    {
        private const string OutputArgument = "--validation-build-output=";

        public static void BuildWebGlRelease()
        {
            string output = ResolveOutput();
            Directory.CreateDirectory(output);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled build scenes were found.");
            }

            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:Multitask";

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;
            UnityEngine.Debug.Log($"[Phase8ValidationBuild] target=WebGL result={report.summary.result} output={output}");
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
