using UnityEditor;
using UnityEditor.Build;

namespace TamilNaduBusSimulator.Editor
{
    public static class AndroidReleaseSetup
    {
        [MenuItem("Tamil Nadu Bus Simulator/Release/Configure Android Foundation")]
        public static void Configure()
        {
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android,
                "com.tamilnadu.bussimulator");
            PlayerSettings.Android.minSdkVersion =
                AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.androidTVCompatibility = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.MTRendering = true;
            PlayerSettings.stripEngineCode = true;
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log(
                "Android release foundation configured. A signing keystore and Play Store assets must be supplied separately.");
        }
    }
}
