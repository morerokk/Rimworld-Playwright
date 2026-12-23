using RimWorld;
using Rokk.Playwright.Components.SpecialConditions;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.SpecialConditions
{
    public class InjuredCrewSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_VGE2_InjuredCrew";

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.VGE_ForcedInjuries));
        }
    }
}
