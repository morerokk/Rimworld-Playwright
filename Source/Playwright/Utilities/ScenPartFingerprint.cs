using RimWorld;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Verse;

namespace Rokk.Playwright.Utilities
{
    /// <summary>
    /// Compares ScenParts by what they would save as, so that two parts with the exact same settings count as equal.
    /// Used by the scenario importer to check that a component generates exactly the parts it claims.
    /// </summary>
    public static class ScenPartFingerprint
    {
        // Whether a part is shown in the scenario summary is cosmetic, components always generate visible parts
        private static readonly Regex HiddenFlagsRegex = new Regex(@"\s*<(visible|summarized)>[^<]*</\1>", RegexOptions.Compiled);
        // Floats are rounded, so that a value that went through some math (like 0.3 -> 30% -> 0.3) still counts as the same
        private static readonly Regex FloatRegex = new Regex(@"-?\d+\.\d+(?:[eE][-+]?\d+)?", RegexOptions.Compiled);

        /// <summary>
        /// The fingerprint of a part. Parts with equal fingerprints have the same settings.
        /// Only works outside of any other saving/loading.
        /// </summary>
        public static string Of(ScenPart part)
        {
            if (part == null)
            {
                return "null";
            }

            string xml = Scribe.saver.DebugOutputFor(part);
            if (xml.NullOrEmpty())
            {
                // Couldn't be serialized, make sure it never equals anything but itself
                return "unserializable:" + part.GetType().FullName + ":" + Guid.NewGuid();
            }

            xml = HiddenFlagsRegex.Replace(xml, "");
            xml = FloatRegex.Replace(xml, match =>
            {
                if (float.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                {
                    return Math.Round(value, 4).ToString("0.####", CultureInfo.InvariantCulture);
                }
                return match.Value;
            });
            return xml;
        }

        /// <summary>
        /// Counts how often each fingerprint occurs in <paramref name="parts"/>.
        /// </summary>
        public static Dictionary<string, int> Count(IEnumerable<ScenPart> parts)
        {
            var result = new Dictionary<string, int>();
            foreach (ScenPart part in parts)
            {
                string fingerprint = Of(part);
                result.TryGetValue(fingerprint, out int count);
                result[fingerprint] = count + 1;
            }
            return result;
        }

        /// <summary>
        /// Whether both collections contain the same parts (same settings, same amounts), in any order.
        /// </summary>
        public static bool SameParts(IEnumerable<ScenPart> a, IEnumerable<ScenPart> b)
        {
            Dictionary<string, int> countA = Count(a);
            Dictionary<string, int> countB = Count(b);
            return countA.Count == countB.Count
                && countA.All(pair => countB.TryGetValue(pair.Key, out int count) && count == pair.Value);
        }

        /// <summary>
        /// The parts of <paramref name="parts"/> that are not in <paramref name="toSubtract"/>, counting duplicates.
        /// </summary>
        public static List<ScenPart> Subtract(IEnumerable<ScenPart> parts, IEnumerable<ScenPart> toSubtract)
        {
            Dictionary<string, int> remove = Count(toSubtract);
            var result = new List<ScenPart>();
            foreach (ScenPart part in parts)
            {
                string fingerprint = Of(part);
                if (remove.TryGetValue(fingerprint, out int count) && count > 0)
                {
                    remove[fingerprint] = count - 1;
                    continue;
                }
                result.Add(part);
            }
            return result;
        }
    }
}
