using System;
using System.IO;
using TamilNaduBusSimulator.Core;
using TamilNaduBusSimulator.Services;
using TamilNaduBusSimulator.UI;
using TamilNaduBusSimulator.WorldData;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TamilNaduBusSimulator.Editor
{
    public static class ConductorSceneInstaller
    {
        private const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";
        private const string ManifestPath =
            "Assets/WorldData/Catalogs/WorldCatalogManifest.asset";

        [MenuItem("Tamil Nadu Bus Simulator/Install Conductor Runtime in Bootstrap")]
        public static void InstallInBootstrap()
        {
            if (!File.Exists(BootstrapScenePath))
                throw new FileNotFoundException(
                    "Bootstrap scene is missing. Create it from the existing starter-scene menu.",
                    BootstrapScenePath);
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            WorldCatalogManifest manifest =
                AssetDatabase.LoadAssetAtPath<WorldCatalogManifest>(ManifestPath);
            if (manifest == null)
            {
                WorldDatabaseBuilder.BuildCatalogFoundation();
                manifest = AssetDatabase.LoadAssetAtPath<WorldCatalogManifest>(ManifestPath);
            }
            if (manifest == null)
                throw new InvalidOperationException(
                    "World catalog builder did not create its manifest at " + ManifestPath + ".");

            Scene scene = EditorSceneManager.OpenScene(
                BootstrapScenePath, OpenSceneMode.Single);
            GameObject gameSystems = GameObject.Find("Game Systems");
            if (gameSystems == null)
                throw new InvalidOperationException(
                    "Bootstrap scene has no Game Systems object; it was not modified.");

            GameSession session = gameSystems.GetComponent<GameSession>();
            if (session == null)
                session = UnityEngine.Object.FindAnyObjectByType<GameSession>(FindObjectsInactive.Include);
            if (session == null)
                throw new InvalidOperationException(
                    "Bootstrap Game Systems object has no GameSession; it was not modified.");

            ConductorRuntime runtime = gameSystems.GetComponent<ConductorRuntime>();
            if (runtime == null)
                runtime = Undo.AddComponent<ConductorRuntime>(gameSystems);
            var runtimeSerialized = new SerializedObject(runtime);
            runtimeSerialized.FindProperty("catalogManifest").objectReferenceValue = manifest;
            runtimeSerialized.FindProperty("gameSession").objectReferenceValue = session;
            runtimeSerialized.ApplyModifiedPropertiesWithoutUndo();

            ConductorDashboard dashboard = gameSystems.GetComponent<ConductorDashboard>();
            if (dashboard == null)
                dashboard = Undo.AddComponent<ConductorDashboard>(gameSystems);
            var dashboardSerialized = new SerializedObject(dashboard);
            dashboardSerialized.FindProperty("conductorRuntime").objectReferenceValue = runtime;
            dashboardSerialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BootstrapScenePath))
                throw new InvalidOperationException(
                    "Unity failed to save the Bootstrap scene with conductor references.");

            AssetDatabase.SaveAssets();
            Debug.Log(
                "Conductor runtime installed on Bootstrap's existing Game Systems object. " +
                "Route progression must call ConductorRuntime.NotifyStopReached(stopId), and " +
                "a verified passenger distance provider must be registered before ticket issue.");
        }
    }
}
