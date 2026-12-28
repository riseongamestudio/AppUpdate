using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform;
using UnityEditor;
using UnityEngine;

namespace RiseOn.AppUpdate.Platforms.Editor {
    internal enum AppUpdateSimulation { Latest, Available, Required, StoreUnavailable }

    /// <summary>Plays the store in the Editor, as picked on the settings page.</summary>
    internal sealed class AppUpdatePlatformEditor : IAppUpdatePlatform {
        private const string SimulationKey = "RiseOn.AppUpdate.Simulation";

        /// <summary>Kept for this user, not in the project.</summary>
        internal static AppUpdateSimulation Simulation {
            get => (AppUpdateSimulation) EditorDevice.GetInt(SimulationKey);
            set => EditorDevice.SetInt(SimulationKey, (int) value);
        }

        public UniTask<StoreCheck> CheckAsync(CancellationToken token) => UniTask.FromResult(Simulation switch {
            AppUpdateSimulation.Available        => StoreCheck.Found(StoreState.Update, "999.0"),
            AppUpdateSimulation.Required         => StoreCheck.Found(StoreState.Update, "999.0", minimum: "999.0"),
            AppUpdateSimulation.StoreUnavailable => StoreCheck.Failed("Simulated: the store did not answer."),
            _                                    => StoreCheck.Found(StoreState.NoUpdate)
        });

        public async UniTask<Result<AppUpdateCode>> UpdateAsync() {
            if (PlatformSdk.IsIOS) return await AppUpdatePlatform.OpenStorePageAsync();
            // Nobody can answer in batch mode.
            if (Application.isBatchMode) return Result<AppUpdateCode>.Success(AppUpdateCode.Canceled);

            var screen = new PlayUpdateStandIn();
            await screen.ShowAsync();
            if (!screen.Installed) return Result<AppUpdateCode>.Success(AppUpdateCode.Canceled);

            // Google Play closes the game and starts the new version.
            Debug.Log($"{nameof(AppUpdateSdk)}: on a device the new version starts now, so Play mode ends.");
            Simulation = AppUpdateSimulation.Latest;
            EditorApplication.ExitPlaymode();
            return Result<AppUpdateCode>.Success(AppUpdateCode.StoreOpened);
        }
    }
}