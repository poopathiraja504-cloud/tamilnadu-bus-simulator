using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TamilNaduBusSimulator.Editor
{
    public static class AndroidBuildValidator
    {
        [MenuItem("Tamil Nadu Bus Simulator/Release/Validate and Build APK")]
        public static void BuildApk()
        {
            BuildAndroid(false);
        }

        [MenuItem("Tamil Nadu Bus Simulator/Release/Validate and Build AAB")]
        public static void BuildAab()
        {
            BuildAndroid(true);
        }

        private static void BuildAndroid(bool appBundle)
        {
            if (!BuildPipeline.IsBuildTargetSupported(
                BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException(
                    "Unity Android Build Support is not installed.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException(
                        "Unable to switch the active build target to Android.");
            }

            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.androidBuildSystem =
                AndroidBuildSystem.Gradle;

            string buildDirectory = "Build/Android";
            Directory.CreateDirectory(buildDirectory);
            string fileName = appBundle
                ? "TamilNaduBusSimulator.aab"
                : "TamilNaduBusSimulator.apk";
            string outputPath = buildDirectory + "/" + fileName;

            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Android " + (appBundle ? "AAB" : "APK") +
                    " build failed with result " + report.summary.result +
                    " and " + report.summary.totalErrors + " errors.");
            }

            Debug.Log(
                "Android " + (appBundle ? "AAB" : "APK") +
                " validation build succeeded: " + outputPath +
                "\nSize: " + report.summary.totalSize +
                " bytes\nKeystore validation and Play Console processing remain required.");
        }

        private static string[] GetEnabledScenes()
        {
            var scenes = new System.Collections.Generic.List<string>();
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
}
