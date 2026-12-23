using System;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.AppUpdate {
    /// <summary>Everything a game calls: the running version, the check, the prompt and the update.</summary>
    public static class AppUpdateSdk {
        internal const string PostponedKey = "RiseOn.AppUpdate.PostponedAt", SkippedKey = "RiseOn.AppUpdate.SkippedRelease";

        internal static readonly AppUpdateBootStep boot = new();

        // Set by the Remote Config module while that pack is installed: a key's value, or null until it can be read.
        internal static Func<int, string> remoteMinimum;

        private static AppUpdateTexts texts;
        private static bool prompting;

        /// <summary>Checks at startup and prompts as set in Project Settings > RiseOn > App Update.</summary>
        public static BootStep Boot => boot;

        /// <summary>The version the player runs, for a settings or about screen.</summary>
        public static string CurrentVersion => Application.version;

        /// <summary>What the last finished check found; null before one finished.</summary>
        public static AppUpdateInfo Info { get; private set; }

        /// <summary>The words of the prompt. A game in another language assigns its own; null goes back to Project Settings > RiseOn > App Update.</summary>
        public static AppUpdateTexts Texts { get => texts ?? AppUpdateSettings.Current.texts; set => texts = value; }

        /// <summary>Asks the store for a newer version and compares this one with the minimum version. Works without <see cref="Boot"/>.<br/>
        /// Fails with <see cref="AppUpdateCode.Unsupported"/>, <see cref="AppUpdateCode.NotFromStore"/> or <see cref="AppUpdateCode.StoreUnavailable"/>.
        /// A version below the minimum succeeds with <see cref="AppUpdateStatus.Required"/> even when the store does not answer.</summary>
        public static async UniTask<Result<AppUpdateInfo, AppUpdateCode>> CheckAsync(CancellationToken token = default) {
            token.ThrowIfCancellationRequested();
            var platform = AppUpdatePlatform.Installed;
            if (platform == null) return Result<AppUpdateInfo, AppUpdateCode>.Failure(AppUpdateCode.Unsupported, Unsupported(nameof(CheckAsync)));

            StoreCheck store;
            try {
                store = await platform.CheckAsync(token);
            } catch (Exception error) when (error is not OperationCanceledException) {
                store = StoreCheck.Failed("The store check failed. Try again later.", exception: error);
            }
            token.ThrowIfCancellationRequested();

            var result = Evaluate(CurrentVersion, store.Minimum ?? MinimumVersion(), store);
            if (result.IsSuccess) Info = result.Value;
            return result;
        }

        internal static Result<AppUpdateInfo, AppUpdateCode> Evaluate(string current, string minimum, StoreCheck store) {
            var supported = minimum == null || AppVersion.Compare(current, minimum) >= 0;
            if (supported && store.State is StoreState.Failed or StoreState.NotListed) {
                return Result<AppUpdateInfo, AppUpdateCode>.Failure(store.State is StoreState.NotListed ? AppUpdateCode.NotFromStore : AppUpdateCode.StoreUnavailable, store.Error);
            }

            // A prompt nobody can satisfy would lock the player out, so a store that surely has nothing newer wins over the minimum version.
            if (!supported && store.State is StoreState.NoUpdate) {
                Debug.LogWarning($"{nameof(AppUpdateSdk)}: {current} is below the minimum version {minimum}, but the store offers this device no update. Raise the minimum version only after the new version reached every player.");
            }
            var status = !supported && store.State is not StoreState.NoUpdate ? AppUpdateStatus.Required
                       : store.State is StoreState.Update ? AppUpdateStatus.Available
                       : AppUpdateStatus.Latest;
            return Result<AppUpdateInfo, AppUpdateCode>.Success(new AppUpdateInfo(status, current, store.Version, minimum, supported, store.Release), AppUpdateCode.Checked);
        }

        private static string MinimumVersion() {
            var settings = AppUpdateSettings.Current;
            var remote   = settings.minimumVersionKey != 0 ? remoteMinimum?.Invoke(settings.minimumVersionKey) : null;
            if (!string.IsNullOrWhiteSpace(remote)) {
                if (AppVersion.TryParse(remote, out _)) return remote.Trim();

                Debug.LogError($"{nameof(AppUpdateSdk)}: the Remote Config minimum version \"{remote}\" is not a version such as 1.4.0, so the settings page's is used.");
            }
            return AppVersion.TryParse(settings.minimumVersion, out _) ? settings.minimumVersion.Trim() : null;
        }

        /// <summary>Shows the update prompt and starts the update when the player agrees.<br/>
        /// Succeeds with <see cref="AppUpdateCode.StoreOpened"/>, <see cref="AppUpdateCode.Postponed"/>, <see cref="AppUpdateCode.Skipped"/> or <see cref="AppUpdateCode.Canceled"/>.
        /// A required update has only the Update button. Ask again when the player comes back without it, as <see cref="Boot"/> does.</summary>
        /// <param name="info">A check whose status is Available or Required.</param>
        public static async UniTask<Result<AppUpdateCode>> PromptAsync(AppUpdateInfo info, CancellationToken token = default) {
            if (info == null) throw new ArgumentNullException(nameof(info));
            if (info.Status is AppUpdateStatus.Latest) throw new ArgumentException("There is no update to prompt for. Check info.Status first.", nameof(info));
            token.ThrowIfCancellationRequested();
            if (AppUpdatePlatform.Installed == null) return Result<AppUpdateCode>.Failure(AppUpdateCode.Unsupported, Unsupported(nameof(PromptAsync)));
            if (prompting) return Result<AppUpdateCode>.Failure(AppUpdateCode.Busy, new ResultError(nameof(PromptAsync), "The update prompt is already open. Wait for the first call to finish."));

            prompting = true;
            try {
                var choice = await AppUpdateDialog.AskAsync(AppUpdatePrompt.For(info, Texts, AppUpdateSettings.Current.sortingOrder), token);
                if (choice is not AppUpdateChoice.Update) {
                    var skip = choice is AppUpdateChoice.Skip;
                    PlayerPrefs.SetString(skip ? SkippedKey : PostponedKey, skip ? info.Release : DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
                    PlayerPrefs.Save();
                    return Result<AppUpdateCode>.Success(skip ? AppUpdateCode.Skipped : AppUpdateCode.Postponed);
                }
            } finally { prompting = false; }

            return await UpdateAsync(token);
        }

        /// <summary>Starts the update without a prompt, for a game's own button. Google Play updates over the game; otherwise the game's store page opens.<br/>
        /// Succeeds with <see cref="AppUpdateCode.StoreOpened"/> or <see cref="AppUpdateCode.Canceled"/>. Canceling the token ends only this wait.</summary>
        public static async UniTask<Result<AppUpdateCode>> UpdateAsync(CancellationToken token = default) {
            token.ThrowIfCancellationRequested();
            var platform = AppUpdatePlatform.Installed;
            if (platform == null) return Result<AppUpdateCode>.Failure(AppUpdateCode.Unsupported, Unsupported(nameof(UpdateAsync)));

            PlayerPrefs.DeleteKey(PostponedKey);
            PlayerPrefs.DeleteKey(SkippedKey);
            try {
                return await platform.UpdateAsync().AttachExternalCancellation(token);
            } catch (Exception error) when (error is not OperationCanceledException) {
                return Result<AppUpdateCode>.Failure(AppUpdateCode.StoreUnavailable, new ResultError(nameof(UpdateAsync), "The store could not open. Try again later.", exception: error));
            }
        }

        /// <summary>Whether to show the prompt without the player asking for it, as <see cref="Boot"/> decides.<br/>
        /// False for the latest version, for a version the player skipped, and for the days after Later set in Project Settings > RiseOn > App Update. A required update is always true. The Editor forgets Later and Skip.</summary>
        public static bool ShouldPrompt(AppUpdateInfo info) {
            if (info == null) throw new ArgumentNullException(nameof(info));
            return info.Status is AppUpdateStatus.Required
                || info.Status is AppUpdateStatus.Available && (Application.isEditor || !IsSkipped(info) && !IsPostponed(AppUpdateSettings.Current.remindAfterDays, DateTime.UtcNow));
        }

        /// <summary>Whether the player skipped this release or a newer one, which the App Store's lookup may forget for a while.</summary>
        internal static bool IsSkipped(AppUpdateInfo info) => PlayerPrefs.GetString(SkippedKey) is { Length: > 0 } skipped && AppVersion.Compare(info.Release, skipped) <= 0;

        /// <summary>Whether the player chose Later less than <paramref name="days"/> ago. A clock set back does not count.</summary>
        internal static bool IsPostponed(float days, DateTime now) =>
            long.TryParse(PlayerPrefs.GetString(PostponedKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)
         && now.Ticks >= ticks && now.Ticks - ticks < (double) days * TimeSpan.TicksPerDay;

        private static ResultError Unsupported(string operation) => new(operation, $"Updates come from Google Play and the App Store only, not on {Application.platform}.");

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() {
            Info      = null;
            texts     = null;
            prompting = false;
        }
    }
}