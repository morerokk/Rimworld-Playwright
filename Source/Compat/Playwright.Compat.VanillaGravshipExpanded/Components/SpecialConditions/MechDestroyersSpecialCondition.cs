using RimWorld;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded.Components.SpecialConditions
{
    public class MechDestroyersSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_VGE_MechDestroyers";
        public override bool HasHelp => true;

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            // The destroyers only spawn on empty space terrain. Imported scenarios can have their forced map as a custom part.
            return playwright.Origin?.StartsInSpace == true || ScenPartUtils.StartsInSpace(playwright.CustomScenParts);
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.VGE_ScenPart_SpawnMechDestroyers));
        }
    }
}
