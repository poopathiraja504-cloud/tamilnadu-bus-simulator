using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace TamilNaduBusSimulator.Editor
{
    public static class PlayStoreReadinessValidator
    {
        [MenuItem("Tamil Nadu Bus Simulator/Release/Validate Play Store Readiness")]
        public static void Validate()
        {
            var issues = new List<string>();
            string androidId =
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (androidId != "com.tamilnadu.bussimulator")
                issues.Add("Unexpected Android application ID: " + androidId);
            if (PlayerSettings.Android.targetArchitectures !=
                AndroidArchitecture.ARM64)
                issues.Add("Release build must include ARM64.");
            if (!PlayerSettings.Android.useCustomKeystore)
                issues.Add("Production signing keystore is not configured.");
            if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
                issues.Add("Bundle/version name is not configured.");
            if (!BuildPipeline.IsBuildTargetSupported(
                BuildTargetGroup.Android, BuildTarget.Android))
                issues.Add("Android build support is unavailable.");
            if (!File.Exists("Assets/Scenes/Bootstrap.unity"))
                issues.Add("Bootstrap scene is missing.");

            string reportPath =
                "Assets/PlayStoreReadinessReport.txt";
            string title =
                "Tamil Nadu Bus Simulator - Play Store Readiness\n\n";
            string body = issues.Count == 0
                ? "No structural Play Store settings blockers detected.\n"
                : "Structural blockers:\n- " +
                  string.Join("\n- ", issues.ToArray()) + "\n";
            body +=
                "\nExternal Play Console requirements:\n" +
                "- Production keystore and key alias backup\n" +
                "- App icon and adaptive icon\n" +
                "- Feature graphic\n" +
                "- Phone screenshots and tablet screenshots if supported\n" +
                "- Privacy policy URL\n" +
                "- Content rating questionnaire\n" +
                "- Data safety declarations\n" +
                "- Target SDK compliance for the submission date\n" +
                "- App signing consent and Play Integrity configuration\n" +
                "- APK/AAB upload, internal testing, closed testing, and production rollout\n";

            File.WriteAllText(reportPath, title + body);
            AssetDatabase.ImportAsset(reportPath);
            Debug.Log(
                "Play Store readiness validation completed: " +
                reportPath + "\n" +
                (issues.Count == 0
                    ? "No structural settings blockers detected."
                    : issues.Count + " structural blocker(s) remain."),
                AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(reportPath));
        }
    }
}
