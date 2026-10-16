using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.ProgressionAgriculture.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Compat.ProgressionAgriculture
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        private static readonly HashSet<string> OriginsCheckedForSeedBundles = new HashSet<string>();

        static Initializer()
        {
            ComponentRegistration.RegisterBoon(new SeedBundlesBoon());
            // When an origin is selected, add a Seed Bundles boon with the scenario's seed bundles by default.
            HookRegistration.RegisterPlaywrightDefaultStructure(OnDefaultStructure);
            HookRegistration.RegisterPlaywrightOriginChanged(OnOriginChanged);
            // Strip any existing seed bundles off the scenario since we are going to offer it in the editor instead.
            HookRegistration.RegisterScenarioPreMutated(StripSeedBundleParts);
        }

        private static void OnDefaultStructure(PlaywrightStructure structure)
        {
            RegisterSeedBundleDefaults();
            AddSeedBundlesBoonForOrigin(structure, structure.Origin);
        }

        /// <summary>
        /// Registers the Seed Bundles boon as a default boon for every origin whose base scenario has seed bundles.
        /// </summary>
        /// <remarks>
        /// Origins can also be registered by other compatibility layers, so this is done lazily.
        /// </remarks>
        private static void RegisterSeedBundleDefaults()
        {
            foreach (OriginComponent origin in OriginComponent.GetAvailableOrigins())
            {
                // The imported scenario is chosen after the origin is selected, so it can't have defaults.
                if (origin is ImportOrigin || !OriginsCheckedForSeedBundles.Add(origin.Id))
                {
                    continue;
                }

                Scenario scenario = origin.BasedOnScenario?.scenario;
                if (scenario == null || SeedBundlesBoon.FromScenario(scenario) == null)
                {
                    continue;
                }

                OriginDefaultsRegistration.RegisterDefaultBoon(origin.Id, () => SeedBundlesBoon.FromScenario(scenario));
            }
        }

        private static void OnOriginChanged(PlaywrightStructure structure, OriginComponent newOrigin)
        {
            structure.Boons.RemoveAll(boon => boon is SeedBundlesBoon);
            AddSeedBundlesBoonForOrigin(structure, newOrigin);
        }

        private static void AddSeedBundlesBoonForOrigin(PlaywrightStructure structure, OriginComponent origin)
        {
            if (origin == null || origin is ImportOrigin)
            {
                return;
            }

            Scenario scenario = origin.BasedOnScenario?.scenario;
            if (scenario == null)
            {
                return;
            }

            SeedBundlesBoon boon = SeedBundlesBoon.FromScenario(scenario);
            if (boon != null)
            {
                structure.Boons.Add(boon);
            }
        }

        private static void StripSeedBundleParts(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts, bool dryRun)
        {
            // Imported scenarios keep their seed bundles, as the boon can't be auto-filled for them.
            if (playwright.Origin is ImportOrigin)
            {
                return;
            }

            parts.RemoveAll(SeedBundlesBoon.IsSeedBundlePart);
        }
    }
}
