using System;
using System.Collections.Generic;
using TamilNaduBusSimulator.WorldData;
using TamilNaduBusSimulator.Traffic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.AddressableAssets;

namespace TamilNaduBusSimulator.Editor
{
    public static class ReleaseReadinessValidator
    {
        [MenuItem("Tamil Nadu Bus Simulator/Release/Generate Readiness Report")]
        public static void GenerateReport()
        {
            var issues = new List<string>();
            string[] requiredScenes =
            {
                "Assets/Scenes/Bootstrap.unity",
                "Assets/Scenes/Login.unity",
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Profile.unity",
                "Assets/Scenes/Garage.unity",
                "Assets/Scenes/RouteSelection.unity",
                "Assets/Scenes/TamilNaduWorld.unity",
                "Assets/Scenes/Loading.unity"
            };

            foreach (string scene in requiredScenes)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                    issues.Add("Missing generated scene: " + scene);
            }

            string[] catalogPaths =
            {
                "Assets/WorldData/VisualCatalogs/TamilNaduVisualAssetCatalog.asset",
                "Assets/WorldData/VisualCatalogs/GarageVehicleCatalog.asset",
                "Assets/WorldData/VisualCatalogs/TamilNaduTrafficCatalog.asset"
            };
            foreach (string path in catalogPaths)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                    issues.Add("Missing catalog asset: " + path);
            }

            VisualAssetCatalog visual =
                AssetDatabase.LoadAssetAtPath<VisualAssetCatalog>(catalogPaths[0]);
            if (visual != null)
            {
                int awaiting = 0;
                foreach (VisualAssetRecord record in visual.Records)
                {
                    if (record != null &&
                        record.readiness != VisualAssetReadiness.ReadyForIntegration)
                        awaiting++;
                }
                if (awaiting > 0)
                    issues.Add(awaiting +
                               " visual assets still await licensed content and integration.");
            }

            ProductionAssetManifest production =
                AssetDatabase.LoadAssetAtPath<ProductionAssetManifest>(
                    "Assets/WorldData/Release/ProductionAssetManifest.asset");
            if (production == null)
            {
                issues.Add("Production asset manifest is missing.");
            }
            else if (production.ValidatedCount() != production.Requirements.Count)
            {
                issues.Add(
                    production.Requirements.Count - production.ValidatedCount() +
                    " production asset requirements are not licensed, integrated, LOD-complete, mobile-validated, and Addressables-registered.");
            }

            TrafficLaneGraphCatalog lanes =
                AssetDatabase.LoadAssetAtPath<TrafficLaneGraphCatalog>(
                    "Assets/WorldData/Release/TrafficLaneGraphCatalog.asset");
            if (lanes == null)
            {
                issues.Add("Priority traffic lane graph catalog is missing.");
            }
            else
            {
                int unvalidated = 0;
                foreach (TrafficLaneGraphRecord record in lanes.Records)
                {
                    if (record == null || !record.validated)
                        unvalidated++;
                }
                if (unvalidated > 0)
                    issues.Add(unvalidated +
                               " priority route lane graphs are not authored and validated.");
            }

            if (AddressableAssetSettingsDefaultObject.GetSettings(false) == null)
                issues.Add("Addressables project settings are missing.");
            if (!BuildPipeline.IsBuildTargetSupported(
                BuildTargetGroup.Android, BuildTarget.Android))
                issues.Add("Unity Android build support is unavailable.");
            if (PlayerSettings.Android.targetArchitectures !=
                AndroidArchitecture.ARM64)
                issues.Add("Android release architecture is not ARM64.");
            if (string.IsNullOrWhiteSpace(
                PlayerSettings.Android.keystoreName) ||
                PlayerSettings.Android.useCustomKeystore == false)
                issues.Add("A release keystore is not configured.");

            string reportPath =
                "Assets/ReleaseReadinessReport.txt";
            System.IO.File.WriteAllText(reportPath,
                "Tamil Nadu Bus Simulator - Release Readiness Report\n" +
                "Generated UTC: " + DateTime.UtcNow.ToString("O") + "\n" +
                "Unity: " + Application.unityVersion + "\n\n" +
                (issues.Count == 0
                    ? "No structural release blockers detected.\n"
                    : "Structural blockers:\n- " +
                      string.Join("\n- ", issues.ToArray()) + "\n"));
            AssetDatabase.ImportAsset(reportPath);
            Debug.Log(
                "Release readiness report: " + reportPath + "\n" +
                (issues.Count == 0
                    ? "No structural blockers detected."
                    : issues.Count + " blocker(s) remain."),
                AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(reportPath));
        }
    }
}
