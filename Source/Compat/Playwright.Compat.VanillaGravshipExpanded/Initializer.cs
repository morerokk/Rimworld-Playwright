using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.VanillaGravshipExpanded.Components.Boons;
using Rokk.Playwright.Compat.VanillaGravshipExpanded.Components.SpecialConditions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        private static readonly HashSet<string> OriginsCheckedForGravships = new HashSet<string>();

        static Initializer()
        {
            ComponentRegistration.RegisterBoon(new StartingGravshipBoon());
            ComponentRegistration.RegisterSpecialCondition(new MechDestroyersSpecialCondition());

            // Vanilla Gravship Expanded patches the mech destroyers into the scenario that this origin is based on
            OriginDefaultsRegistration.RegisterDefaultSpecialCondition("Origins.Gravship", () => new MechDestroyersSpecialCondition());
            HookRegistration.RegisterPlaywrightDefaultStructure(RegisterGravshipDefaults);

            // Strip the parts that our components add instead, so that the player can change or remove them.
            HookRegistration.RegisterScenarioPreMutated(StripGravshipParts);
            HookRegistration.RegisterScenarioPostMutated(EnsureStartingGravship);
        }

        /// <summary>
        /// Registers the Starting Gravship boon as a default boon for every origin whose base scenario lets the player choose a gravship.
        /// </summary>
        /// <remarks>
        /// Origins can also be registered by other compatibility layers (such as the one for Chapter 2), so this is done lazily.
        /// </remarks>
        private static void RegisterGravshipDefaults(PlaywrightStructure structure)
        {
            foreach (OriginComponent origin in OriginComponent.GetAvailableOrigins())
            {
                // The imported scenario is chosen after the origin is selected, so it can't have defaults.
                if (origin is ImportOrigin || !OriginsCheckedForGravships.Add(origin.Id))
                {
                    continue;
                }

                Scenario scenario = origin.BasedOnScenario?.scenario;
                if (scenario == null || StartingGravshipBoon.FromScenario(scenario) == null)
                {
                    continue;
                }

                OriginDefaultsRegistration.RegisterDefaultBoon(origin.Id, () => StartingGravshipBoon.FromScenario(scenario));
            }
        }

        private static void StripGravshipParts(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts, bool dryRun)
        {
            // Imported scenarios keep their own parts, as the components can't be auto-filled for them.
            if (playwright.Origin is ImportOrigin)
            {
                return;
            }

            parts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.VGE_ChooseStartingGravship || part.def == DefOfs.ScenPartDefOf.VGE_ScenPart_SpawnMechDestroyers);
        }

        /// <summary>
        /// Without the part, a gravship arrival uses vanilla's ship, which isn't made for Vanilla Gravship Expanded and starts without any astrofuel.
        /// So let the player choose a ship even if they don't have the boon.
        /// </summary>
        private static void EnsureStartingGravship(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts, bool dryRun)
        {
            if (ScenPartUtils.GetArrivalMethod(parts) == PlayerPawnsArriveMethod.Gravship && GravshipPartUtils.FindPart(parts) == null)
            {
                parts.Add(GravshipPartUtils.MakePart(GravshipPartUtils.DefaultShipClass, GravshipPartUtils.DefaultAstrofuel, GravshipPartUtils.DefaultOxygen));
            }
        }
    }
}
