using System;
using System.Runtime.InteropServices;
using Unity.Scripting.LifecycleManagement;

namespace TamilNaduBusSimulator.Infrastructure
{
    public sealed class SecureTokenStore
    {
        public string Get(string key)
        {
            ValidateKey(key);
#if UNITY_EDITOR
            return EditorTokenStore.Get(key);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using (UnityEngine.AndroidJavaClass store =
                   new UnityEngine.AndroidJavaClass("com.tamilnadubussimulator.security.SecureTokenStore"))
                return store.CallStatic<string>("get", key);
#elif UNITY_IOS && !UNITY_EDITOR
            IntPtr result = TSBLoadSecureString(key);
            if (result == IntPtr.Zero)
                return null;

            try
            {
                return Marshal.PtrToStringAnsi(result);
            }
            finally
            {
                TSBFreeString(result);
            }
#else
            throw new PlatformNotSupportedException("Secure token storage is implemented for Android and iOS.");
#endif
        }

        public void Set(string key, string value)
        {
            ValidateKey(key);
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("A non-empty secure-store value is required.", nameof(value));

#if UNITY_EDITOR
            EditorTokenStore.Set(key, value);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using (UnityEngine.AndroidJavaClass store =
                   new UnityEngine.AndroidJavaClass("com.tamilnadubussimulator.security.SecureTokenStore"))
                store.CallStatic("put", key, value);
#elif UNITY_IOS && !UNITY_EDITOR
            if (TSBStoreSecureString(key, value) != 0)
                throw new InvalidOperationException("iOS Keychain rejected the secure token write.");
#else
            throw new PlatformNotSupportedException("Secure token storage is implemented for Android and iOS.");
#endif
        }

        public void Remove(string key)
        {
            ValidateKey(key);
#if UNITY_EDITOR
            EditorTokenStore.Remove(key);
#elif UNITY_ANDROID && !UNITY_EDITOR
            using (UnityEngine.AndroidJavaClass store =
                   new UnityEngine.AndroidJavaClass("com.tamilnadubussimulator.security.SecureTokenStore"))
                store.CallStatic("remove", key);
#elif UNITY_IOS && !UNITY_EDITOR
            if (TSBRemoveSecureString(key) != 0)
                throw new InvalidOperationException("iOS Keychain rejected the secure token deletion.");
#else
            throw new PlatformNotSupportedException("Secure token storage is implemented for Android and iOS.");
#endif
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("A secure-store key is required.", nameof(key));
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int TSBStoreSecureString(string key, string value);
        [DllImport("__Internal")] private static extern IntPtr TSBLoadSecureString(string key);
        [DllImport("__Internal")] private static extern int TSBRemoveSecureString(string key);
        [DllImport("__Internal")] private static extern void TSBFreeString(IntPtr value);
#endif

#if UNITY_EDITOR
        private static class EditorTokenStore
        {
            [NoAutoStaticsCleanup]
            private static readonly System.Collections.Generic.Dictionary<string, string> Values =
                new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);

            public static string Get(string key)
            {
                Values.TryGetValue(key, out string value);
                return value;
            }

            public static void Set(string key, string value)
            {
                Values[key] = value;
            }

            public static void Remove(string key)
            {
                Values.Remove(key);
            }
        }
#endif
    }
}