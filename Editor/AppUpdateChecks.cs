using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RiseOn.AppUpdate.Editor {
    /// <summary>What must hold before a build. The settings page and the CLI show the same list.</summary>
    internal sealed class AppUpdateChecks : IPreprocessBuildWithReport {
        public int callbackOrder => int.MinValue;

        public void OnPreprocessBuild(BuildReport report) {
            if (report.summary.platform is not BuildTarget.Android and not BuildTarget.iOS) return;

            var issues   = Issues().ToList();
            var blocking = issues.Where(issue => issue.Blocking).Select(issue => issue.Message).ToList();
            if (blocking.Count > 0) throw new BuildFailedException("App Update: fix these in Project Settings > RiseOn > App Update before building:\n- " + string.Join("\n- ", blocking));

            foreach (var issue in issues) Debug.LogWarning("App Update: " + issue.Message);
        }

        internal static IEnumerable<SettingsIssue> Issues() => Issues(AppUpdateSettingsProvider.Find(), PlayerSettings.bundleVersion);

        internal static IEnumerable<SettingsIssue> Issues(AppUpdateSettings settings, string buildVersion) {
            if (!AppVersion.TryParse(buildVersion, out _)) {
                yield return Issue(false, "version.format", $"The game's version \"{buildVersion}\" is not numbers between dots, such as 1.4.0, so it can not be compared with the store's. Change it in Player settings.", null);
            }

            // Without the asset the defaults hold, which is a valid setup.
            if (!settings) yield break;

            if (SettingsAssetUtility.OutsideResources<AppUpdateSettings>(AppUpdateSettings.ResourceName) is { } outside) {
                yield return new SettingsIssue(BuildTarget.NoTarget, true, $"{outside} is outside a Resources folder, so the game cannot load it and runs with the defaults.", "Move it", () => SettingsAssetUtility.MoveToResources<AppUpdateSettings>(AppUpdateSettings.ResourceName))
                    .WithIdentity("settings.outside-resources", "settings", "Move the App Update settings into a Resources folder.");
            }

            if (!string.IsNullOrWhiteSpace(settings.minimumVersion)) {
                if (!AppVersion.TryParse(settings.minimumVersion, out _)) {
                    yield return Issue(true, "minimum.format", $"The minimum version \"{settings.minimumVersion}\" is not numbers between dots, such as 1.4.0.", nameof(AppUpdateSettings.minimumVersion));
                } else if (AppVersion.Compare(buildVersion, settings.minimumVersion) < 0) {
                    yield return Issue(true, "minimum.above-build", $"This build, {buildVersion}, is below the minimum version {settings.minimumVersion}, so it would ask its own players to update.", nameof(AppUpdateSettings.minimumVersion));
                }
            }

            var installed = RemoteConfigModule.InstalledVersion;
            if (settings.minimumVersionKey != 0 && RemoteConfigModule.keys == null) {
                yield return new SettingsIssue(BuildTarget.NoTarget, false, $"The minimum version has a Remote Config key, but {(installed == null ? "that pack is not installed" : $"{RemoteConfigModule.Package} {installed} is not supported")}. Install {RemoteConfigModule.Package} {RemoteConfigModule.Range}, or the page's minimum version is used."
                                             , "Install it", RemoteConfigModule.Install, settings, nameof(AppUpdateSettings.minimumVersionKey)).WithIdentity("remote-config.missing", "minimum-version-key", "Install a supported Remote Config pack for the minimum version key.");
            } else if (RemoteConfigModule.IsMissing(settings.minimumVersionKey)) {
                yield return Issue(true, "minimum-key.missing", "The Remote Config key of the minimum version no longer exists. Pick another one or No Remote Key.", nameof(AppUpdateSettings.minimumVersionKey));
            }

            var view = settings.customView;
            if (view && (!UnityEditor.PrefabUtility.IsPartOfPrefabAsset(view) || view.transform.parent != null || !view.enabled || !view.gameObject.activeSelf)) {
                yield return Issue(true, "custom-view.invalid", "Custom View must be a prefab with an enabled AppUpdateView on its active root.", nameof(AppUpdateSettings.customView));
            }

            var texts = settings.texts;
            if (new[] { texts.title, texts.message, texts.requiredTitle, texts.requiredMessage, texts.update, texts.later, texts.skip }.Any(string.IsNullOrWhiteSpace)) {
                yield return Issue(false, "texts.empty", "The update prompt has an empty text.", nameof(AppUpdateSettings.texts));
            }

            SettingsIssue Issue(bool blocking, string rule, string message, string field) =>
                new SettingsIssue(BuildTarget.NoTarget, blocking, message, fieldAsset: field == null ? null : settings, fieldPath: field).WithIdentity(rule, field ?? "settings", message);
        }
    }
}