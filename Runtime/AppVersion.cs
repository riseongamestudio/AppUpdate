using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace RiseOn.AppUpdate {
    /// <summary>Versions as the stores show them: numbers between dots. Missing parts are zero, and a suffix such as "-beta" does not count.</summary>
    internal static class AppVersion {
        private static readonly Regex format = new(@"^\s*(\d{1,18}(\.\d{1,18})*)", RegexOptions.CultureInvariant);

        internal static bool TryParse(string text, out long[] parts) {
            var match = format.Match(text ?? "");
            parts = match.Success ? match.Groups[1].Value.Split('.').Select(long.Parse).ToArray() : null;
            return match.Success;
        }

        /// <summary>Below, at or above zero. A text that is no version is never older or newer.</summary>
        internal static int Compare(string first, string second) {
            if (!TryParse(first, out var a) || !TryParse(second, out var b)) return 0;

            for (var i = 0; i < Math.Max(a.Length, b.Length); i++) {
                var order = (i < a.Length ? a[i] : 0).CompareTo(i < b.Length ? b[i] : 0);
                if (order != 0) return order;
            }
            return 0;
        }
    }
}