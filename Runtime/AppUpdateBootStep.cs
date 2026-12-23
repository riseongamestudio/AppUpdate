using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.AppUpdate {
    internal enum AppUpdateBootStage { Check, Prompt }

    internal sealed class AppUpdateBootStep : BootStep {
        // Set by the Remote Config module while that pack is installed.
        internal static BootStep remoteConfig;

        public override string Name => "App Update";
        public override bool CanRetry => true;

        public override BootStepSettings CreateDefaults() {
            // An update check must not keep players out while they are offline. A project that wants otherwise changes these in its boot profile.
            var result = new BootStepSettings { FailureTitle = "Could not check for updates", FailureMessage = "Please check your connection and try again.", OnFailure = BootFailureMode.Continue, TimeLimit = 10 };
            result.Stages.Add(new(nameof(AppUpdateBootStage.Check), "Checking for updates"));
            result.Stages.Add(new(nameof(AppUpdateBootStage.Prompt), "Update available"));
            return result;
        }

        public override void Declare(BootDeclaration declaration) {
            declaration.Stages<AppUpdateBootStage>();
            if (remoteConfig != null && AppUpdateSettings.Current.minimumVersionKey != 0) declaration.After(remoteConfig);
        }

        public override UniTask<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) =>
            action is BootAction.Continue ? UniTask.FromResult(BootResult.Degraded("The player goes on without the update check", postcondition: true)) : base.RecoverAsync(action, context, token);

        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            context.Begin(AppUpdateBootStage.Check);
            context.Indeterminate();
            var check = await AppUpdateSdk.CheckAsync(token);
            if (!check.IsSuccess) {
                return check.Code is AppUpdateCode.StoreUnavailable ? Failed(check, nameof(AppUpdateBootStage.Check)) : BootResult.NotApplicable(check.Error.Message, postcondition: true);
            }

            var info     = check.Value;
            var settings = AppUpdateSettings.Current;
            if (info.Status is AppUpdateStatus.Latest) return BootResult.Succeeded(info.ToString());
            if (settings.promptAtBoot is AppUpdateBootPrompt.Off || info.Status is AppUpdateStatus.Available && settings.promptAtBoot is AppUpdateBootPrompt.RequiredOnly) return BootResult.Succeeded(info + ", no prompt at boot");
            if (!AppUpdateSdk.ShouldPrompt(info)) return BootResult.Succeeded(info + ", postponed or skipped by the player");

            context.Begin(AppUpdateBootStage.Prompt);
            using (await context.WaitForPlayerAsync(token)) {
                while (true) {
                    var prompt = await AppUpdateSdk.PromptAsync(info, token);
                    if (!prompt.IsSuccess) return Failed(prompt, nameof(AppUpdateBootStage.Prompt));
                    if (info.Status is AppUpdateStatus.Available) return BootResult.Succeeded($"{info}, {prompt.Code}");
                    // Only a game's own view can decline a required update: the game lets the player in.
                    if (prompt.Code is AppUpdateCode.Postponed or AppUpdateCode.Skipped) return BootResult.Degraded("The player goes on without the required update", postcondition: true);

                    // The player is back without the update, so the prompt stays.
                    await context.NextFrameAsync(token);
                }
            }

            static BootResult Failed(Result<AppUpdateCode> result, string phase) =>
                BootResult.Failed(new BootFailure("RiseOn.AppUpdate", result.Code.ToString(), phase, "Could not check for updates", result.Error.Message, new[] { BootAction.Retry, BootAction.Continue }, exception: result.Error.Exception));
        }
    }
}