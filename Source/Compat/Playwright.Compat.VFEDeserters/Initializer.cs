using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.VFEDeserters.Components.Origins;
using Rokk.Playwright.Compat.VFEDeserters.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Exceptions;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.VFEDeserters
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterOrigin(new NewSafehavenOrigin());
            ComponentRegistration.RegisterSpecialCondition(new DesertersSpecialCondition());
            HookRegistration.RegisterScenarioPostMutated(CheckEmpire);

            new Harmony("rokk.playwright.compat.vfedeserters").PatchAll();
        }

        /// <summary>
        /// VFE Deserters throws an error during world generation if there is no Empire to desert from.
        /// The player can still change the factions after choosing the special condition, so check it when building the scenario.
        /// </summary>
        private static void CheckEmpire(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts, bool dryRun)
        {
            if (!playwright.SpecialConditions.Any(specialCondition => specialCondition.Id == DesertersSpecialCondition.ComponentId))
            {
                return;
            }

            if (DesertersSpecialCondition.IsEmpireAllied(playwright))
            {
                throw new PlaywrightBuilderException("Playwright.Components.SpecialConditions.Compat_VFED_Deserters.ErrorEmpireAllied".Translate(), playwright);
            }
            if (DesertersSpecialCondition.IsEmpireRemoved(playwright))
            {
                throw new PlaywrightBuilderException("Playwright.Components.SpecialConditions.Compat_VFED_Deserters.ErrorEmpireRemoved".Translate(), playwright);
            }
        }
    }
}
