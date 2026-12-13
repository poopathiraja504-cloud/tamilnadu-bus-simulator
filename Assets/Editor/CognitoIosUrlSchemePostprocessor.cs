#if UNITY_EDITOR && UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace TamilNaduBusSimulator.Editor
{
    public static class CognitoIosUrlSchemePostprocessor
    {
        [PostProcessBuild(100)]
        public static void RegisterCognitoCallback(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS)
                return;

            string plistPath = System.IO.Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            PlistElementArray urlTypes = plist.root.values.ContainsKey("CFBundleURLTypes")
                ? plist.root["CFBundleURLTypes"].AsArray()
                : plist.root.CreateArray("CFBundleURLTypes");

            var urlType = urlTypes.AddDict();
            urlType.SetString("CFBundleURLName", "com.tamilnadubussimulator.cognito");
            PlistElementArray schemes = urlType.CreateArray("CFBundleURLSchemes");
            schemes.AddString("tamilbus");
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
