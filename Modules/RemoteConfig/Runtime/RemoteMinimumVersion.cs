using RiseOn.RemoteConfig;
using UnityEngine;

namespace RiseOn.AppUpdate.RemoteConfig {
    /// <summary>Reads the minimum version from the Remote Config key picked on the App Update page.</summary>
    internal static class RemoteMinimumVersion {
#if UNITY_EDITOR
        // The Bootstrap page shows the order of the steps outside Play mode too.
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            AppUpdateBootStep.remoteConfig = RemoteConfigSdk.Boot;
            AppUpdateSdk.remoteMinimum     = key => RemoteConfigSdk.IsReady ? ((RemoteKey) key).Get<string>().Value : null;
        }
    }
}