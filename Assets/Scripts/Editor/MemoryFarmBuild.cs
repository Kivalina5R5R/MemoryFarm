using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fortal.Editor
{
    // บาส 2026-12-11: Tools > Memory Farm > Build For Main Arena builds the Windows player into
    // D:/WORK/Unity/Main Arena Game/Memory Farm, and refuses to when the scene would ship without real UWB:
    // the 2026-12-09 build went out with UWBManager's Transport Mode left on Simulation, so no tag was read at all.
    // The same build runs when the file Library/MemoryFarmBuild.request appears (its text may hold another output
    // folder); what happened is written to Library/MemoryFarmBuild/report.txt.
    [InitializeOnLoad]
    public static class MemoryFarmBuild
    {
        const string ScenePath = "Assets/Scenes/MemoryFarm.unity";
        const string DefaultFolder = "D:/WORK/Unity/Main Arena Game/Memory Farm";
        const string ExeName = "Memory Farm.exe";
        const string RequestPath = "Library/MemoryFarmBuild.request";
        const string ReportPath = "Library/MemoryFarmBuild/report.txt";

        static double nextCheck;

        static MemoryFarmBuild()
        {
            EditorApplication.update += WatchForRequest;
        }

        static void WatchForRequest()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            string folder = File.ReadAllText(RequestPath).Trim();
            File.Delete(RequestPath);
            EditorApplication.delayCall += () => Run(string.IsNullOrEmpty(folder) ? DefaultFolder : folder);
        }

        [MenuItem("Tools/Memory Farm/Build For Main Arena")]
        static void BuildFromMenu() => Run(DefaultFolder);

        static void Run(string folder)
        {
            var report = new StringBuilder();
            report.AppendLine($"Memory Farm build, {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            try
            {
                string refusal = WhyNotReady();
                if (refusal != null)
                {
                    report.AppendLine("RESULT: NOT BUILT");
                    report.AppendLine(refusal);
                }
                else
                {
                    Build(folder, report);
                }
            }
            catch (Exception e)
            {
                report.AppendLine("RESULT: FAILED");
                report.AppendLine(e.ToString());
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("[MemoryFarmBuild] " + report);
        }

        // null when the build may run, otherwise the reason it must not.
        static string WhyNotReady()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "The Editor is in Play Mode. Stop it and build again.";

            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (scene.isDirty) return $"The open scene \"{scene.name}\" has unsaved changes. Save or discard them, then build again.";
            }

            // The build takes the scene file as saved, so that file is what is checked.
            if (!File.Exists(ScenePath)) return $"{ScenePath} is missing.";
            Match mode = Regex.Match(File.ReadAllText(ScenePath), @"^\s*transportMode:\s*(\d+)", RegexOptions.Multiline);
            if (!mode.Success) return "No UWBManager (transportMode) was found in the scene.";
            if (mode.Groups[1].Value != "0")
            {
                return $"UWBManager's Transport Mode is {(mode.Groups[1].Value == "2" ? "Simulation" : "Udp")}, not Serial: " +
                    "the arena's tags would not be read. Set it to Serial, save the scene, then build again.";
            }
            return null;
        }

        static void Build(string folder, StringBuilder report)
        {
            string exe = Path.Combine(folder, ExeName).Replace('\\', '/');
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            report.AppendLine(summary.result == BuildResult.Succeeded ? "RESULT: BUILT" : $"RESULT: {summary.result.ToString().ToUpperInvariant()}");
            report.AppendLine($"output: {exe}");
            report.AppendLine($"errors: {summary.totalErrors}, warnings: {summary.totalWarnings}, " +
                $"size: {summary.totalSize / (1024 * 1024)} MB, time: {summary.totalTime.TotalSeconds:0} s");
            report.AppendLine("scene: UWB Transport Mode = Serial");
        }
    }
}
