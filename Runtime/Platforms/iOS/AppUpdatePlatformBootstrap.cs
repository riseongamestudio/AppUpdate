using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.IOS {
    internal static class AppUpdatePlatformBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (Application.platform is not RuntimePlatform.IPhonePlayer) return;

            AppUpdatePlatform.Install(new AppUpdatePlatformIOS());
        }
    }
}