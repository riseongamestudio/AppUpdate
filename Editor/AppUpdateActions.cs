using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using RiseOn.AppUpdate.Platforms.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.AppUpdate.Editor {
    [InitializeOnLoad]
    internal static class AppUpdateActionRegistration {
        static AppUpdateActionRegistration() {
            Revision.RegisterContext("appupdate.authoring", () => EditorJsonUtility.ToJson(AppUpdateSettingsProvider.Find()) + AppUpdatePlatformEditor.Simulation);
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<EmptyActionInput>(new AppUpdateAction(AppUpdateAction.Create), actions);
            ProviderRegistry.Register<EmptyActionInput>(new AppUpdateAction(AppUpdateAction.Validate), actions);
            ProviderRegistry.Register<AppUpdateSimulationInput>(new AppUpdateAction(AppUpdateAction.Simulate), actions);
            ProviderRegistry.Register(new AppUpdateIssueProvider(), actions.ToArray());
        }
    }

    internal sealed class AppUpdateIssueProvider : IIssueProvider {
        public string Id => "appupdate";
        public string DisplayName => "RiseOn App Update";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) => SettingsIssueProjection.DescribeAll(Id, AppUpdateChecks.Issues());
    }

    [Serializable]
    internal sealed class AppUpdateSimulationInput {
        [JsonProperty(Required = Required.Always)] public AppUpdateSimulation simulation;
    }

    /// <summary>What the settings page does beside editing fields, for the CLI. The fields are set with <c>core.settings.set</c>.</summary>
    internal sealed class AppUpdateAction : ICoreAction {
        internal const string Create = "appupdate.settings.create";
        internal const string Validate = "appupdate.settings.validate";
        internal const string Simulate = "appupdate.simulation.set";

        public ActionDescriptor Descriptor { get; }

        internal AppUpdateAction(string id) {
            Descriptor = new ActionDescriptor {
                id = id, headless = true, requiresRequestId = id == Create, kind = id == Validate ? ActionKind.Edit : ActionKind.Mutation,
                description = id switch {
                    Create   => "Create the App Update settings asset with the default values",
                    Validate => "Check the App Update settings as a build does",
                    _        => "Choose what the store answers in the Editor's Play mode"
                },
                sideEffects = id switch {
                    Create   => "Creates the project's App Update settings asset",
                    Validate => "None",
                    _        => "Changes only this user's Editor simulation"
                }
            };
        }

        public ActionPlan Preview(string inputJson) {
            Parse(inputJson);
            var plan = new ActionPlan { actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
            if (Descriptor.id == Create && !AppUpdateSettingsProvider.Find()) plan.changes = new List<FileChange> { SettingsAssetUtility.PlannedChange<AppUpdateSettings>(AppUpdateSettings.ResourceName) };
            return plan;
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Descriptor.id || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };

            switch (Descriptor.id) {
                case Validate:
                    var blocking = AppUpdateChecks.Issues().Where(issue => issue.Blocking).Select(issue => issue.Message).ToList();
                    return blocking.Count == 0 ? new ActionResult { status = "validated" } : NeedsInput(string.Join("\n", blocking));
                case Create:
                    if (AppUpdateSettingsProvider.Find()) return new ActionResult { status = "noOp" };
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return NeedsInput("Stop Play mode first.");
                    IssueService.RequireMutation();
                    AppUpdateSettingsProvider.LoadOrCreate();
                    break;
                default:
                    var picked = Parse(plan.inputJson).simulation;
                    if (AppUpdatePlatformEditor.Simulation == picked) return new ActionResult { status = "noOp" };
                    AppUpdatePlatformEditor.Simulation = picked;
                    break;
            }
            return new ActionResult { status = "applied", changed = true };

            static ActionResult NeedsInput(string message) => new() { status = "needsInput", errorCode = "needsInput", message = message };
        }

        private AppUpdateSimulationInput Parse(string json) {
            if (Descriptor.id == Simulate) return ActionInput.Parse<AppUpdateSimulationInput>(json);
            ActionInput.Parse<EmptyActionInput>(json);
            return null;
        }
    }
}