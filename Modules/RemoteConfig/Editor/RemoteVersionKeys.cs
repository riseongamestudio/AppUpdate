using System;
using System.Collections.Generic;
using System.Reflection;
using RiseOn.AppUpdate.Editor;
using RiseOn.RemoteConfig;
using UnityEditor;

namespace RiseOn.AppUpdate.RemoteConfig.Editor {
    /// <summary>Lists the project's string keys for the App Update page.</summary>
    [InitializeOnLoad]
    internal static class RemoteVersionKeys {
        private static readonly List<(string Name, int Value)> keys = Find();

        static RemoteVersionKeys() { RemoteConfigModule.keys = () => keys; }

        // The pack's source generator gives each key a property of its value's type and an enum member of the same name.
        private static List<(string Name, int Value)> Find() {
            var found = new List<(string Name, int Value)>();
            foreach (var property in typeof(RemoteKeys).GetProperties(BindingFlags.Public | BindingFlags.Static)) {
                if (property.PropertyType == typeof(RemoteValue<string>) && Enum.TryParse<RemoteKey>(property.Name, out var key)) found.Add((property.Name, (int) key));
            }
            return found;
        }
    }
}