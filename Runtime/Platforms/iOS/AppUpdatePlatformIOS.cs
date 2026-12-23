using System;
using System.Runtime.InteropServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseOn.AppUpdate.Platforms.IOS {
    /// <summary>Reads the App Store's public listing and opens the game's page. iOS has no update over the game.</summary>
    internal sealed class AppUpdatePlatformIOS : IAppUpdatePlatform {
        private const int Timeout = 15;

        private AppStoreListing listing;

        public bool IsDark => ROAppUpdateIsDark() is not 0;

        public async UniTask<StoreCheck> CheckAsync(CancellationToken token) {
            try {
                listing = await Find(token) ?? listing;
            } catch (UnityWebRequestException error) {
                return StoreCheck.Failed("The App Store did not answer: " + error.Error, "HTTP", error.ResponseCode.ToString(), error);
            }
            return listing == null
                ? StoreCheck.NotListed($"The App Store does not list {Application.identifier} yet.")
                : listing.Check(AppUpdateSdk.CurrentVersion, UnityEngine.iOS.Device.systemVersion);
        }

        public async UniTask<Result<AppUpdateCode>> UpdateAsync() {
            // A required update can be known while the store check failed, so look the page up now.
            if (listing == null) await CheckAsync(CancellationToken.None);
            if (string.IsNullOrEmpty(listing?.trackViewUrl)) {
                return Result<AppUpdateCode>.Failure(AppUpdateCode.StoreUnavailable, new ResultError(nameof(AppUpdateSdk.UpdateAsync), "The game's App Store page is unknown. Check the connection, and that the game is on sale."));
            }

            PlannedLeave.Next();
            Application.OpenURL(listing.trackViewUrl);
            return Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened);
        }

        // The player's region first. Without a region Apple looks in the United States only.
        private static async UniTask<AppStoreListing> Find(CancellationToken token) {
            var region = Marshal.PtrToStringAnsi(ROAppUpdateRegion());
            return string.IsNullOrEmpty(region) ? await Get(null, token) : await Get(region, token) ?? await Get(null, token);

            static async UniTask<AppStoreListing> Get(string region, CancellationToken token) {
                using var request = UnityWebRequest.Get(AppStoreListing.Url(Application.identifier, region, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
                request.timeout = Timeout;
                await request.SendWebRequest().WithCancellation(token);
                return AppStoreListing.Parse(request.downloadHandler.text);
            }
        }

        [DllImport("__Internal")]
        private static extern int ROAppUpdateIsDark();

        [DllImport("__Internal")]
        private static extern IntPtr ROAppUpdateRegion();
    }
}