using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core.PlatformKit;
using UnityEngine;

namespace RiseOn.AppUpdate {
    /// <summary>Shows the project's own view, or the platform's own dialog.</summary>
    internal static class AppUpdateDialog {
        internal static async UniTask<AppUpdateChoice> AskAsync(AppUpdatePrompt prompt, CancellationToken token) {
            var custom = AppUpdateSettings.Current.customView;
            if (custom != null) {
                AppUpdateView view = null;
                try {
                    view = UnityEngine.Object.Instantiate(custom);
                    UnityEngine.Object.DontDestroyOnLoad(view.gameObject);
                    return await view.ShowAsync(prompt, token);
                } catch (Exception error) when (error is not OperationCanceledException || !token.IsCancellationRequested) {
                    // The player still has to be able to answer.
                    Debug.LogException(error);
                    Debug.LogError($"{nameof(AppUpdateSdk)}: the custom update view failed, so the device's dialog is shown.");
                } finally {
                    if (view != null) UnityEngine.Object.Destroy(view.gameObject);
                }
            }

            var choices = new List<AppUpdateChoice>();
            var actions = new List<PlatformAlertAction>();
            Add(AppUpdateChoice.Update, prompt.Update);
            Add(AppUpdateChoice.Skip, prompt.Skip);
            Add(AppUpdateChoice.Later, prompt.Later, PlatformAlertActionStyle.Cancel);
            return choices[await PlatformAlert.ShowAsync(new PlatformAlertRequest(prompt.Title, prompt.Message, actions), token)];

            void Add(AppUpdateChoice choice, string text, PlatformAlertActionStyle style = PlatformAlertActionStyle.Default) {
                if (text == null) return;
                choices.Add(choice);
                actions.Add(new PlatformAlertAction(text, style));
            }
        }
    }
}