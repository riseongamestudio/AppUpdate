using System;
using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.IOS {
    /// <summary>The game's entry in Apple's public lookup, which can lag about a day behind a release.</summary>
    [Serializable]
    internal sealed class AppStoreListing {
        [Serializable]
        private sealed class Lookup {
            public AppStoreListing[] results;
        }

        // Named by Apple.
        public string version;
        public string minimumOsVersion;
        public string trackViewUrl;

        /// <summary>Null when the store does not list the game.</summary>
        internal static AppStoreListing Parse(string json) => JsonUtility.FromJson<Lookup>(json)?.results is { Length: > 0 } results ? results[0] : null;

        internal static string Url(string bundleId, string region, long stamp) =>
            // The stamp keeps caches between the player and Apple from answering.
            $"https://itunes.apple.com/lookup?bundleId={Uri.EscapeDataString(bundleId)}{(string.IsNullOrEmpty(region) ? "" : "&country=" + Uri.EscapeDataString(region))}&stamp={stamp}";

        internal StoreCheck Check(string current, string osVersion) {
            if (AppVersion.Compare(version, current) <= 0) return StoreCheck.Found(StoreState.NoUpdateSeen, version);
            return StoreCheck.Found(AppVersion.Compare(osVersion, minimumOsVersion) < 0 ? StoreState.NoUpdate : StoreState.Update, version);
        }
    }
}