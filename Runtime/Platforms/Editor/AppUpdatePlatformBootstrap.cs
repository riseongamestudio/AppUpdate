using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.Editor {
    internal static class AppUpdatePlatformBootstrap {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install() {
            if (!Application.isEditor) return;

            AppUpdatePlatform.Install(new AppUpdatePlatformEditor());
        }
    }
}