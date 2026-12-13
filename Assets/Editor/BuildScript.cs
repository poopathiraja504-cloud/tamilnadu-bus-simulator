using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    private const string OutputDirectory = "Build/Android";
    private const string ApkOutputPath =
        OutputDirectory + "/TamilNaduBusSimulator-debug.apk";

    public static void ValidateCompile()
    {
        Debug.Log(
            "UNITY_COMPILE_VALIDATION_SUCCESS: assemblies loaded and compile sentinel invoked.");
    }

    public static void BuildDebugApk()
    {
        if (!BuildPipeline.IsBuildTargetSupported(
            BuildTargetGroup.Android, BuildTarget.Android))
        {
            throw new InvalidOperationException(
                "Android Build Support is not installed for this Unity editor.");
        }

        Directory.CreateDirectory(OutputDirectory);
        Directory.CreateDirectory("Build/logs");

        EditorUserBuildSettings.SwitchActiveBuildTarget(
            BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        PlayerSettings.SetScriptingBackend(
            NamedBuildTarget.Android,
            ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures =
            AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(
            NamedBuildTarget.Android,
            "com.tamilnadu.bussimulator");

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = GetEnabledScenes(),
            locationPathName = ApkOutputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.Development |
                      BuildOptions.AllowDebugging |
                      BuildOptions.ConnectWithProfiler
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Debug APK build failed: " + summary.result +
                ", errors=" + summary.totalErrors);
        }

        Debug.Log(
            "DEBUG APK build succeeded: " + ApkOutputPath +
            "\nSize: " + summary.totalSize + " bytes");
    }

    private static string[] GetEnabledScenes()
    {
        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
                scenes.Add(scene.path);
        }

        if (scenes.Count == 0)
            throw new InvalidOperationException(
                "No enabled scenes are configured in Build Settings.");

        return scenes.ToArray();
    }
}
