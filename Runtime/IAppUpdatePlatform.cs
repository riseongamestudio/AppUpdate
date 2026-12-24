using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform;

namespace RiseOn.AppUpdate {
    internal enum StoreState {
        Update,
        /// <summary>The store surely has nothing newer for this device.</summary>
        NoUpdate,
        /// <summary>The store shows nothing newer, but what it shows may be old.</summary>
        NoUpdateSeen,
        NotListed,
        Failed
    }

    /// <summary>What a store answered.</summary>
    internal sealed class StoreCheck {
        internal StoreState State { get; private set; }
        internal string Version { get; private set; }
        /// <summary>Tells the offered release from older ones: the store version, or the version code on Android.</summary>
        internal string Release { get; private set; }
        internal ResultError Error { get; private set; }
        /// <summary>Replaces the project's minimum version; only the Editor's simulation sets it.</summary>
        internal string Minimum { get; private set; }

        internal static StoreCheck Found(StoreState state, string version = null, string minimum = null, string release = null) => new() { State = state, Version = version, Minimum = minimum, Release = release ?? version };
        internal static StoreCheck NotListed(string message, string vendorDomain = null, string vendorCode = null) => new() { State = StoreState.NotListed, Error = new ResultError(nameof(AppUpdateSdk.CheckAsync), message, vendorDomain, vendorCode) };
        internal static StoreCheck Failed(string message, string vendorDomain = null, string vendorCode = null, Exception exception = null) => new() { State = StoreState.Failed, Error = new ResultError(nameof(AppUpdateSdk.CheckAsync), message, vendorDomain, vendorCode, exception) };
    }

    internal interface IAppUpdatePlatform {
        UniTask<StoreCheck> CheckAsync(CancellationToken token);
        UniTask<Result<AppUpdateCode>> UpdateAsync();
    }

    internal static class AppUpdatePlatform {
        /// <summary>Null where there is no store.</summary>
        internal static IAppUpdatePlatform Installed { get; private set; }
        internal static void Install(IAppUpdatePlatform platform) { Installed = platform; }

        /// <summary>For a store that cannot update over the game. Completes when the player is back.</summary>
        internal static async UniTask<Result<AppUpdateCode>> OpenStorePageAsync() {
            var page = await PlatformSdk.OpenStorePageAsync();
            return page.IsSuccess
                ? Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened)
                : Result<AppUpdateCode>.Failure(AppUpdateCode.StoreUnavailable, new ResultError(nameof(AppUpdateSdk.UpdateAsync), page.Error.Message, exception: page.Error.Exception));
        }
    }
}