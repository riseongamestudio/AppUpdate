namespace RiseOn.AppUpdate {
    public enum AppUpdateStatus {
        /// <summary>The store has nothing newer for this device.</summary>
        Latest,
        /// <summary>The store has a newer version. The player may stay on this one.</summary>
        Available,
        /// <summary>This version is below the game's minimum version, and the player can update.</summary>
        Required
    }

    /// <summary>What a finished check found.</summary>
    public sealed class AppUpdateInfo {
        public AppUpdateStatus Status { get; }

        /// <summary>The version the player runs.</summary>
        public string CurrentVersion { get; }

        /// <summary>The version in the store. Null on Android, because Google Play does not tell it, and when only the minimum version is known.</summary>
        public string StoreVersion { get; }

        /// <summary>The oldest version the game supports; null when the project sets none.</summary>
        public string MinimumVersion { get; }

        /// <summary>False when this version is below <see cref="MinimumVersion"/>.<br/>
        /// It can be false while <see cref="Status"/> is <see cref="AppUpdateStatus.Latest"/>: the store does not offer the player the new version yet.</summary>
        public bool IsSupported { get; }

        /// <summary>What Skip remembers: see <see cref="StoreCheck.Release"/>.</summary>
        internal string Release { get; }

        internal AppUpdateInfo(AppUpdateStatus status, string currentVersion, string storeVersion, string minimumVersion, bool isSupported, string release = null) {
            Status         = status;
            CurrentVersion = currentVersion;
            StoreVersion   = storeVersion;
            MinimumVersion = minimumVersion;
            IsSupported    = isSupported;
            Release        = release;
        }

        public override string ToString() => $"{Status} (current {CurrentVersion}, store {StoreVersion ?? "unknown"}, minimum {MinimumVersion ?? "none"})";
    }

    public enum AppUpdateCode {
        /// <summary>The check finished; read its value.</summary>
        Checked,
        /// <summary>The store's update screen or the game's store page is open.</summary>
        StoreOpened,
        /// <summary>The player chose Later.</summary>
        Postponed,
        /// <summary>The player chose to skip this version.</summary>
        Skipped,
        /// <summary>The player closed Google Play's update screen.</summary>
        Canceled,
        /// <summary>Not Android or iOS.</summary>
        Unsupported,
        /// <summary>This build does not come from the store, or the store does not list the game yet.</summary>
        NotFromStore,
        /// <summary>The store did not answer or could not open.</summary>
        StoreUnavailable,
        /// <summary>An update prompt is already open.</summary>
        Busy
    }
}