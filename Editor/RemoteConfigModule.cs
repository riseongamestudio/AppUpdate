using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace RiseOn.AppUpdate.Editor {
    /// <summary>The Remote Config key of the minimum version: a drop-down of that pack's string keys, or a way to install the pack.</summary>
    internal static class RemoteConfigModule {
        internal const string Package = "com.riseon.remoteconfig";
        internal const string Version = "6.0.0";
        internal const string Range = ">=6.0.0 <7.0.0";

        private const string Tooltip = "A Remote Config string key whose value, such as 1.4.0, replaces the minimum version. An empty value keeps the page's.";

        private static readonly GUIContent none = new("No Remote Config", $"Install {Package} {Range} to set the minimum version without a new build.");

        // Set by the module's own assembly, which compiles only with a supported Remote Config.
        internal static Func<IReadOnlyList<(string Name, int Value)>> keys;

        internal static string InstalledVersion => PackageInfo.FindForPackageName(Package)?.version;

        internal static bool IsMissing(int key) {
            if (key == 0 || keys == null) return false;
            foreach (var entry in keys()) {
                if (entry.Value == key) return false;
            }
            return true;
        }

        internal static void Draw(Rect rect, int current, Action<int> picked) {
            if (keys == null) {
                var button = new Rect(rect.xMax - Section.ButtonWidth, rect.y, Section.ButtonWidth, rect.height);
                rect.xMax = button.x - 2;
                using (new EditorGUI.DisabledScope(true)) EditorGUI.DropdownButton(rect, none, FocusType.Passive, EditorStyles.popup);
                GUI.Label(rect, new GUIContent("", none.tooltip));
                using (new EditorGUI.DisabledScope(PackageJobs.IsRunning)) {
                    if (Section.IconButton(button, SdfIconType.Download, $"Install {Package} {Version}")) Install();
                }
                return;
            }

            var choices = new List<(string Name, int Value)> { ("No Remote Key", 0) };
            choices.AddRange(keys());
            if (IsMissing(current)) choices.Add(($"Missing ({current})", current));
            ChoiceFieldUtility.Value(rect, choices, current, picked);
            GUI.Label(rect, new GUIContent("", Tooltip));
        }

        internal static void Install() { PackageJobs.Change("Installing Remote Config", new[] { Package + "@" + Version }, null); }
    }
}