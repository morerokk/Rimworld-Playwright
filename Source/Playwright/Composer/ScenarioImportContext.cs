using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.Composer
{
    /// <summary>
    /// The state of a scenario that is being imported into a Playwright.
    /// Components claim the parts they recognize from <see cref="RemainingParts"/>, whatever is left over becomes a custom part.
    /// </summary>
    public class ScenarioImportContext
    {
        private static readonly FieldInfo PartsField = AccessTools.Field(typeof(Scenario), "parts");

        /// <summary>
        /// A copy of the scenario being imported. Never the scenario itself, so it's safe to look at, but don't change it.
        /// </summary>
        public Scenario Source { get; }

        /// <summary>
        /// The Playwright that is being built.
        /// </summary>
        public PlaywrightStructure Structure { get; }

        /// <summary>
        /// Every part of the source scenario that hasn't been claimed yet.
        /// Includes the player faction and surface layer parts, which are claimed by the origin.
        /// </summary>
        public List<ScenPart> RemainingParts { get; }

        /// <summary>
        /// Lines for the import report, for anything the player should know about.
        /// </summary>
        public List<string> Notes { get; } = new List<string>();

        // Fingerprints of the remaining parts don't change, cache them
        private readonly Dictionary<ScenPart, string> FingerprintCache = new Dictionary<ScenPart, string>(ReferenceEqualityComparer.Instance);
        // The origin-only scenario is compared against a lot while components claim parts, cache its fingerprints per origin
        private object CachedOriginFingerprintsFor;
        private Dictionary<string, int> CachedOriginFingerprints;

        /// <param name="source">The scenario to import. Is copied, the original is never changed.</param>
        public ScenarioImportContext(Scenario source, PlaywrightStructure structure)
        {
            Source = source.CopyForEditing();
            Structure = structure;
            RemainingParts = Source.AllParts.Where(part => part != null).ToList();
        }

        /// <summary>
        /// Remaining parts with the given def.
        /// </summary>
        public List<T> RemainingOfDef<T>(ScenPartDef def) where T : ScenPart
        {
            if (def == null)
            {
                return new List<T>();
            }
            return RemainingParts
                .Where(part => part.def == def)
                .OfType<T>()
                .ToList();
        }

        /// <summary>
        /// Remove a part from the remaining parts, meaning it's handled by whatever claimed it.
        /// </summary>
        public void Consume(ScenPart part)
        {
            RemainingParts.Remove(part);
        }

        public void Consume(IEnumerable<ScenPart> parts)
        {
            foreach (ScenPart part in parts.ToList())
            {
                Consume(part);
            }
        }

        public void AddNote(string note)
        {
            Notes.Add(note);
        }

        public string Fingerprint(ScenPart part)
        {
            if (!FingerprintCache.TryGetValue(part, out string fingerprint))
            {
                fingerprint = ScenPartFingerprint.Of(part);
                FingerprintCache[part] = fingerprint;
            }
            return fingerprint;
        }

        /// <summary>
        /// For every part in <paramref name="parts"/>, finds a different remaining part with the exact same settings.
        /// Returns null if any of them can't be found. Doesn't claim anything.
        /// </summary>
        public List<ScenPart> FindRemaining(IEnumerable<ScenPart> parts)
        {
            List<ScenPart> pool = RemainingParts.ToList();
            var result = new List<ScenPart>();
            foreach (ScenPart part in parts)
            {
                string fingerprint = ScenPartFingerprint.Of(part);
                int index = pool.FindIndex(candidate => Fingerprint(candidate) == fingerprint);
                if (index < 0)
                {
                    return null;
                }
                result.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return result;
        }

        /// <summary>
        /// The scenario that the currently chosen origin generates by itself, without any other components.
        /// Returns a new copy every time, so it can be changed freely.
        /// </summary>
        public Scenario MakeOriginScenario()
        {
            if (Structure.Origin == null)
            {
                throw new InvalidOperationException("The origin has to be imported before anything that depends on it.");
            }

            // Generated fresh every time: CopyForEditing doesn't deep-copy every part, and components may change the parts they're given
            Scenario scenario = new PlaywrightBuilder().MakeOriginScenario(Structure.Origin);

            // Only the CustomOrigin's settings change during an import, and only before components get their turn
            if (CachedOriginFingerprintsFor != Structure.Origin || CachedOriginFingerprints == null)
            {
                CachedOriginFingerprints = ScenPartFingerprint.Count(scenario.AllParts.Where(part => part != null));
                CachedOriginFingerprintsFor = Structure.Origin;
            }
            return scenario;
        }

        /// <summary>
        /// Forget what the origin generates. Call this after changing the origin's settings during an import.
        /// </summary>
        public void InvalidateOriginScenario()
        {
            CachedOriginFingerprints = null;
        }

        /// <summary>
        /// The parts that <paramref name="component"/> adds to a scenario that only has the current origin in it.
        /// <paramref name="changesOrigin"/> is true if the component also changes or removes any of the origin's parts.
        /// Returns null if the component can't be applied (for example, if it throws a builder error).
        /// </summary>
        public List<ScenPart> GetGeneratedParts(PlaywrightComponent component, out bool changesOrigin)
        {
            changesOrigin = false;
            Scenario scenario = MakeOriginScenario();
            List<ScenPart> parts = (List<ScenPart>)PartsField.GetValue(scenario);
            try
            {
                component.MutateScenario(scenario, parts);
            }
            catch (PlaywrightBuilderException)
            {
                return null;
            }
            catch (Exception ex)
            {
                Log.Warning($"[Playwright] Component {component.Id} threw an error while checking it for a scenario import: {ex}");
                return null;
            }

            var originCounts = new Dictionary<string, int>(CachedOriginFingerprints);
            var added = new List<ScenPart>();
            foreach (ScenPart part in scenario.AllParts.Where(part => part != null))
            {
                string fingerprint = ScenPartFingerprint.Of(part);
                if (originCounts.TryGetValue(fingerprint, out int count) && count > 0)
                {
                    originCounts[fingerprint] = count - 1;
                }
                else
                {
                    added.Add(part);
                }
            }
            changesOrigin = originCounts.Values.Any(count => count > 0);
            return added;
        }

        /// <summary>
        /// Whether everything <paramref name="component"/> generates with its current settings is still in the remaining parts,
        /// without it changing anything about the origin. Doesn't claim anything.
        /// </summary>
        public bool CanClaim(PlaywrightComponent component)
        {
            return FindClaimableParts(component) != null;
        }

        /// <summary>
        /// Claims everything <paramref name="component"/> generates with its current settings, if all of it is in the remaining parts
        /// and the component doesn't change anything about the origin. Components that generate nothing can't claim anything.
        /// </summary>
        /// <returns>Whether the parts were claimed.</returns>
        public bool TryClaim(PlaywrightComponent component)
        {
            List<ScenPart> claimable = FindClaimableParts(component);
            if (claimable == null)
            {
                return false;
            }
            Consume(claimable);
            return true;
        }

        private List<ScenPart> FindClaimableParts(PlaywrightComponent component)
        {
            List<ScenPart> generated = GetGeneratedParts(component, out bool changesOrigin);
            if (generated == null || changesOrigin || generated.Count == 0)
            {
                return null;
            }
            return FindRemaining(generated);
        }

        /// <summary>
        /// Helper for components that hold a list of entries that each generate a part (items, traits, research, ...).
        /// Clears <paramref name="entries"/>, then turns every candidate part into an entry, keeping only the entries
        /// that make the component generate exactly the parts it was made from. Then claims those parts.
        /// </summary>
        /// <param name="toEntry">Turns a part into an entry. Return null to skip a part that can't be represented.</param>
        /// <returns>Whether any parts were claimed.</returns>
        public bool TryClaimEntries<TPart, TEntry>(PlaywrightComponent component, List<TEntry> entries, IEnumerable<TPart> candidates, Func<TPart, TEntry> toEntry)
            where TPart : ScenPart
        {
            entries.Clear();
            if (CollectEntries(component, entries, candidates, toEntry) == 0)
            {
                return false;
            }
            return TryClaim(component);
        }

        /// <summary>
        /// Like <see cref="TryClaimEntries"/>, but doesn't clear <paramref name="entries"/> and doesn't claim anything.
        /// Useful for components with more than one list (or one list filled from several kinds of parts):
        /// collect every list first, then call <see cref="TryClaim(PlaywrightComponent)"/> once.
        /// </summary>
        /// <returns>How many entries were added.</returns>
        public int CollectEntries<TPart, TEntry>(PlaywrightComponent component, List<TEntry> entries, IEnumerable<TPart> candidates, Func<TPart, TEntry> toEntry)
            where TPart : ScenPart
        {
            int added = 0;
            foreach (TPart part in candidates.ToList())
            {
                TEntry entry;
                try
                {
                    entry = toEntry(part);
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Playwright] Could not read a {part.def?.defName} part for component {component.Id} while importing a scenario: {ex.Message}");
                    continue;
                }

                if (entry == null)
                {
                    continue;
                }

                entries.Add(entry);
                if (CanClaim(component))
                {
                    added++;
                }
                else
                {
                    entries.RemoveAt(entries.Count - 1);
                }
            }
            return added;
        }
    }
}
