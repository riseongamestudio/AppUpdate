using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.Android {
    /// <summary>Google Play's in-app updates, through this package's own Java bridge.</summary>
    internal sealed class AppUpdatePlatformAndroid : IAppUpdatePlatform {
        private const string BridgeClass = "com.riseon.appupdate.PlayUpdate";
        private const string Domain = "com.google.android.play.core.install";

        // The constants of PlayUpdate.java.
        private const int Update = 0, NoUpdate = 1, NotFromPlay = 2, Accepted = 0, Canceled = 1;

        private static AndroidJavaObject Activity {
            get {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                return player.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        public bool IsDark {
            get {
                using var activity      = Activity;
                using var resources     = activity.Call<AndroidJavaObject>("getResources");
                using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
                return (configuration.Get<int>("uiMode") & 0x30) is 0x20;
            }
        }

        public async UniTask<StoreCheck> CheckAsync(CancellationToken token) {
            var (code, error, message) = await Call("check").AttachExternalCancellation(token);
            return code switch {
                Update      => StoreCheck.Found(StoreState.Update, release: message),
                NoUpdate    => StoreCheck.Found(StoreState.NoUpdate),
                NotFromPlay => StoreCheck.NotListed("Google Play did not install this build, so it cannot update it. Test with an internal testing track.", Domain, error.ToString()),
                _           => StoreCheck.Failed("Google Play did not answer: " + message, Domain, error.ToString())
            };
        }

        public async UniTask<Result<AppUpdateCode>> UpdateAsync() {
            using (PlannedLeave.Begin()) {
                var (code, _, _) = await Call("update");
                if (code is Accepted) return Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened);
                if (code is Canceled) return Result<AppUpdateCode>.Success(AppUpdateCode.Canceled);
            }

            // Google Play cannot update over the game here, for example for a build it did not install. Its page may still help.
            PlannedLeave.Next();
            using var bridge   = new AndroidJavaClass(BridgeClass);
            using var activity = Activity;
            return bridge.CallStatic<bool>("openStorePage", activity)
                ? Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened)
                : Result<AppUpdateCode>.Failure(AppUpdateCode.StoreUnavailable, new ResultError(nameof(AppUpdateSdk.UpdateAsync), "This device has no app that opens the game's Google Play page."));
        }

        // The listener comes back on Android's UI thread.
        private static async UniTask<(int Code, int Error, string Message)> Call(string method) {
            var done = new UniTaskCompletionSource<(int, int, string)>();
            using (var bridge = new AndroidJavaClass(BridgeClass))
            using (var activity = Activity) bridge.CallStatic(method, activity, new Listener(done));
            var result = await done.Task;
            await UniTask.SwitchToMainThread();
            return result;
        }

        [UnityEngine.Scripting.Preserve]
        private sealed class Listener : AndroidJavaProxy {
            private readonly UniTaskCompletionSource<(int, int, string)> done;

            public Listener(UniTaskCompletionSource<(int, int, string)> done) : base(BridgeClass + "$Listener") {
                this.done = done;
            }

            // Called by name from Java.
            [UnityEngine.Scripting.Preserve]
            public void onDone(int code, int error, string message) {
                done.TrySetResult((code, error, message));
            }
        }
    }
}