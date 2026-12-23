using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.RimCities.Components.Boons;
using Rokk.Playwright.Compat.RimCities.Components.Origins;
using Rokk.Playwright.Compat.RimCities.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Exceptions;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.RimCities
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterOrigin(new TaskForceOrigin());
            ComponentRegistration.RegisterBoon(new EliteColonistsBoon());
            ComponentRegistration.RegisterBoon(new StandardEquipmentBoon());
            ComponentRegistration.RegisterSpecialCondition(new StartInCitySpecialCondition());
            HookRegistration.RegisterScenarioPostMutated(CheckCitadelFaction);
        }

        private static void CheckCitadelFaction(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts, bool dryRun)
        {
            if (playwright.SpecialConditions.OfType<StartInCitySpecialCondition>().Any(specialCondition => specialCondition.IsMissingCitadelFaction(playwright)))
            {
                throw new PlaywrightBuilderException("Playwright.Components.SpecialConditions.Compat_RimCities_StartInCity.ErrorNoCitadelFaction".Translate(), playwright);
            }
        }
    }
}
