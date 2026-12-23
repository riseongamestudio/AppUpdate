using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEditor;
using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.Editor {
    internal enum AppUpdateSimulation { Latest, Available, Required, StoreUnavailable }

    /// <summary>Plays the store in the Editor, as picked on the settings page.</summary>
    internal sealed class AppUpdatePlatformEditor : IAppUpdatePlatform {
        private const string SimulationKey = "RiseOn.AppUpdate.Simulation";

        /// <summary>Kept for this user, not in the project.</summary>
        internal static AppUpdateSimulation Simulation {
            get => (AppUpdateSimulation) EditorPrefs.GetInt(SimulationKey);
            set => EditorPrefs.SetInt(SimulationKey, (int) value);
        }

        public bool IsDark => EditorGUIUtility.isProSkin;

        public UniTask<StoreCheck> CheckAsync(CancellationToken token) => UniTask.FromResult(Simulation switch {
            AppUpdateSimulation.Available        => StoreCheck.Found(StoreState.Update, "999.0"),
            AppUpdateSimulation.Required         => StoreCheck.Found(StoreState.Update, "999.0", minimum: "999.0"),
            AppUpdateSimulation.StoreUnavailable => StoreCheck.Failed("Simulated: the store did not answer."),
            _                                    => StoreCheck.Found(StoreState.NoUpdate)
        });

        public UniTask<Result<AppUpdateCode>> UpdateAsync() {
            Debug.Log($"{nameof(AppUpdateSdk)}: on a device the store opens now. The Editor's answers are picked in Project Settings > RiseOn > App Update.");
            return UniTask.FromResult(Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened));
        }
    }
}