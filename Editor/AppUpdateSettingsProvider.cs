using RiseOn.Core.Editor;
using RiseOn.AppUpdate.Platforms.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;

namespace RiseOn.AppUpdate.Editor {
    /// <summary>Project Settings > RiseOn > App Update. The settings asset's Inspector only opens this page.</summary>
    internal static class AppUpdateSettingsProvider {
        internal const string PagePath = "Project/RiseOn/App Update";

        private const float KeyWidth = 160;

        private static readonly SettingsTree tree = new();

        [MenuItem("RiseOn/App Update", priority = 1000)]
        internal static void Open() { SettingsService.OpenProjectSettings(PagePath); }

        [SettingsProvider]
        internal static SettingsProvider Create() {
            return new(PagePath, SettingsScope.Project) {
                guiHandler = _ => {
                    using var page = SettingsPage.Begin();
                    var settings = Find();
                    if (!settings && HelpBoxUtility.Draw("The defaults are in use. Create settings to change the prompt or set a minimum version.", MessageType.Info, new GUIContent("Create settings"))) settings = LoadOrCreate();
                    SettingsIssue.Draw(AppUpdateChecks.Issues());
                    RiseOn.Bootstrap.Editor.BootSettingsNavigation.DrawLink(AppUpdateSdk.Boot);
                    if (settings) Draw(settings);
                    DrawSimulation();
                }
              , deactivateHandler = tree.Dispose
              , keywords = new[] { "app", "update", "version", "minimum", "force", "store", "Google Play", "App Store" }
            };
        }

        private static void Draw(AppUpdateSettings settings) {
            var root = tree.Begin(settings);
            DrawMinimum(settings);
            root.Children[nameof(AppUpdateSettings.promptAtBoot)].Draw();
            if (settings.promptAtBoot is not AppUpdateBootPrompt.RequiredOnly) root.Children[nameof(AppUpdateSettings.remindAfterDays)].Draw();

            using (var section = Section.Foldout("RiseOn.AppUpdate.Prompt", "Prompt", "What the player reads. {0} is the product name. A game in another language assigns AppUpdateSdk.Texts.", open: false)) {
                if (section.Open) {
                    foreach (var text in root.Children[nameof(AppUpdateSettings.texts)].Children) text.Draw();
                    root.Children[nameof(AppUpdateSettings.customView)].Draw();
                    root.Children[nameof(AppUpdateSettings.sortingOrder)].Draw();
                }
            }
            tree.End();
        }

        // The version, and at the row's end the Remote Config key that replaces it.
        private static void DrawMinimum(AppUpdateSettings settings) {
            var row = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(true), new GUIContent("Minimum version", "Versions below this one must update. Empty for none. Raise it only after the new version reached every player in both stores."));
            var key = new Rect(row.xMax - KeyWidth, row.y, KeyWidth, row.height);
            row.xMax = key.x - 4;
            EditorGUI.BeginChangeCheck();
            var text = EditorGUI.DelayedTextField(row, settings.minimumVersion);
            if (EditorGUI.EndChangeCheck()) Change(settings, "Set minimum version", () => settings.minimumVersion = text.Trim());
            SettingsFocus.Drawn(settings, nameof(AppUpdateSettings.minimumVersion), row);

            RemoteConfigModule.Draw(key, settings.minimumVersionKey, picked => Change(settings, "Set minimum version key", () => settings.minimumVersionKey = picked));
            SettingsFocus.Drawn(settings, nameof(AppUpdateSettings.minimumVersionKey), key);
        }

        private static void DrawSimulation() {
            EditorGUILayout.Space();
            ChoiceFieldUtility.Enum(new GUIContent("Editor simulation", "What the store answers in the Editor's Play mode. Kept for you only, not in the project."), AppUpdatePlatformEditor.Simulation, picked => {
                AppUpdatePlatformEditor.Simulation = picked;
                RepaintUtility.Request();
            });
        }

        private static void Change(AppUpdateSettings settings, string name, System.Action change) {
            Undo.RecordObject(settings, name);
            change();
            EditorUtility.SetDirty(settings);
            DeferredSave.Request(settings);
        }

        internal static AppUpdateSettings Find() => SettingsAssetUtility.Find<AppUpdateSettings>(AppUpdateSettings.ResourceName);
        internal static AppUpdateSettings LoadOrCreate() => SettingsAssetUtility.LoadOrCreate<AppUpdateSettings>(AppUpdateSettings.ResourceName);
    }

    [CustomEditor(typeof(AppUpdateSettings))]
    internal sealed class AppUpdateSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => AppUpdateSettingsProvider.PagePath;
    }
}