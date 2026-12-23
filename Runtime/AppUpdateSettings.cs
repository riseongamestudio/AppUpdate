using System;
using UnityEngine;

namespace RiseOn.AppUpdate {
    /// <summary>The words of the update prompt. <c>{0}</c> is the product name.</summary>
    [Serializable]
    public sealed class AppUpdateTexts {
        [SerializeField] internal string title = "Update available";
        [SerializeField, TextArea(2, 6)] internal string message = "A new version of {0} is ready. Update now to get the latest content and fixes.";
        [SerializeField] internal string requiredTitle = "Update required";
        [SerializeField, TextArea(2, 6)] internal string requiredMessage = "This version of {0} is no longer supported. Please update to keep playing.";
        [SerializeField] internal string update = "Update";
        [SerializeField] internal string later = "Later";
        [SerializeField] internal string skip = "Skip this version";

        public string Title { get => title; set => title = value; }
        public string Message { get => message; set => message = value; }
        public string RequiredTitle { get => requiredTitle; set => requiredTitle = value; }
        public string RequiredMessage { get => requiredMessage; set => requiredMessage = value; }
        public string Update { get => update; set => update = value; }
        public string Later { get => later; set => later = value; }
        public string Skip { get => skip; set => skip = value; }
    }

    internal enum AppUpdateBootPrompt { Off, RequiredOnly, All }

    /// <summary>The project's choices, edited in Project Settings > RiseOn > App Update and loaded from Resources. Without the asset the defaults hold.</summary>
    internal sealed class AppUpdateSettings : ScriptableObject {
        internal const string ResourceName = "RiseOnAppUpdateSettings";

        [SerializeField, Tooltip("Versions below this one must update. Empty for none. Raise it only after the new version reached every player in both stores.")]
        internal string minimumVersion = "";

        // The number of a Remote Config key, 0 for none. An own type, so the choice stays while that pack is not installed.
        [SerializeField]
        internal int minimumVersionKey;

        [SerializeField, Tooltip("When the boot step shows the prompt. Off only checks: the game reads AppUpdateSdk.Info and decides.")]
        internal AppUpdateBootPrompt promptAtBoot = AppUpdateBootPrompt.All;

        [SerializeField, Min(0), Tooltip("Days before an optional update is offered again after the player chose Later. The Editor asks every time.")]
        internal float remindAfterDays = 3;

        [SerializeField, Tooltip("The game's own prompt: a prefab with an AppUpdateView on its root. Empty for the pack's dialog.")]
        internal AppUpdateView customView;

        [SerializeField, Tooltip("The sorting order of the prompt over the game's other screens.")]
        internal int sortingOrder = 30000;

        [SerializeField]
        internal AppUpdateTexts texts = new();

        private static AppUpdateSettings current;

        internal static AppUpdateSettings Current {
            get {
                if (current) return current;
                current = Resources.Load<AppUpdateSettings>(ResourceName);
                return current ? current : current = CreateInstance<AppUpdateSettings>();
            }
            set => current = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { current = null; }
    }
}