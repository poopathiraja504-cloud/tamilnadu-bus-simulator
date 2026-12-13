using System;
using System.Threading.Tasks;
using TamilNaduBusSimulator.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TamilNaduBusSimulator.UI
{
    public static class VisualSceneRouter
    {
        public const string LoginScene = "Login";
        public const string MainMenuScene = "MainMenu";
        public const string ProfileScene = "Profile";
        public const string GarageScene = "Garage";
        public const string RouteSelectionScene = "RouteSelection";
        public const string WorldScene = "TamilNaduWorld";
        public const string LoadingScene = "Loading";
        public const string BootstrapScene = "Bootstrap";

        [NoAutoStaticsCleanup]
        private static string pendingScene;

        public static string PendingScene { get { return pendingScene; } }

        public static void Load(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                throw new ArgumentException("A destination scene name is required.", nameof(sceneName));
            if (sceneName == LoadingScene)
                throw new InvalidOperationException("The loading scene cannot load itself.");

            pendingScene = sceneName;
            SceneManager.LoadScene(LoadingScene, LoadSceneMode.Single);
        }

        public static void LoadLogin() { Load(LoginScene); }
        public static void LoadMainMenu() { Load(MainMenuScene); }
        public static void LoadProfile() { Load(ProfileScene); }
        public static void LoadGarage() { Load(GarageScene); }
        public static void LoadRouteSelection() { Load(RouteSelectionScene); }
        public static void LoadWorld() { Load(WorldScene); }
        public static void LoadBootstrap() { Load(BootstrapScene); }

        public static bool StartRoute(string routeId)
        {
            if (GameSession.Instance == null)
                throw new InvalidOperationException(
                    "GameSession is unavailable. Enter through the login or Bootstrap scene first.");
            if (!GameSession.Instance.StartRoute(routeId))
                return false;

            LoadBootstrap();
            return true;
        }

        public static async Task LoadPendingSceneAsync(Action<float> reportProgress)
        {
            string destination = pendingScene;
            if (string.IsNullOrWhiteSpace(destination))
                throw new InvalidOperationException(
                    "No destination was set before the loading scene was opened.");

            pendingScene = null;
            AsyncOperation operation = SceneManager.LoadSceneAsync(
                destination, LoadSceneMode.Single);
            if (operation == null)
                throw new InvalidOperationException(
                    "Unity could not begin loading scene '" + destination + "'.");

            while (!operation.isDone)
            {
                if (reportProgress != null)
                    reportProgress(Mathf.Clamp01(operation.progress / 0.9f));
                await Task.Yield();
            }

            if (reportProgress != null)
                reportProgress(1f);
        }
    }
}
