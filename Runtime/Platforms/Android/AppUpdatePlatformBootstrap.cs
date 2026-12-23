using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.Android {
    internal static class AppUpdatePlatformBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.Android) return;

            AppUpdatePlatform.Install(new AppUpdatePlatformAndroid());
        }
    }
}