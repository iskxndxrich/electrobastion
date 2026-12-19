using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MoipBenchBuild
{
    public static void BuildWindows()
    {
        int exitCode = 1;
        bool savedTimingStats = PlayerSettings.enableFrameTimingStats;
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-moipOut");
            if (index < 0 || index + 1 >= args.Length)
                throw new ArgumentException("Usage: -moipOut <absolute Windows exe path> [-moipLz4hc] [-moipDev]");

            string output = args[index + 1];
            string root = Path.GetPathRoot(output);
            if (string.IsNullOrEmpty(root) || root.Length < 3 ||
                !string.Equals(Path.GetExtension(output), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("-moipOut must be an absolute path ending in .exe.");
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            List<string> scenes = new();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled) scenes.Add(scene.path);
            }
            if (scenes.Count == 0) throw new InvalidOperationException("No enabled build scenes.");

            BuildOptions options = BuildOptions.None;
            if (Array.IndexOf(args, "-moipLz4hc") >= 0) options |= BuildOptions.CompressWithLz4HC;
            if (Array.IndexOf(args, "-moipDev") >= 0) options |= BuildOptions.Development;

            // Bake the timings flag only into builds made by this recipe, not into project settings.
            PlayerSettings.enableFrameTimingStats = true;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            BuildSummary summary = report.summary;
            Debug.Log($"[MOIP build] {summary.result}; options={options}; bytes={summary.totalSize}; " +
                       $"errors={summary.totalErrors}; warnings={summary.totalWarnings}; output={summary.outputPath}");
            if (summary.result == BuildResult.Succeeded) exitCode = 0;
        }
        catch (Exception error)
        {
            Debug.LogError($"[MOIP build] {error}");
        }
        finally
        {
            PlayerSettings.enableFrameTimingStats = savedTimingStats;
            if (Application.isBatchMode) EditorApplication.Exit(exitCode);
        }
    }
}
