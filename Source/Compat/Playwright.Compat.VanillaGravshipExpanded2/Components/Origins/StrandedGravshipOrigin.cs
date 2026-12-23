using RimWorld;
using Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.SpecialConditions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.Origins
{
    public class StrandedGravshipOrigin : OriginComponent
    {
        public override string Id => "Origins.Compat_VGE2_StrandedGravship";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.VGE_TheGravship;
        public override List<SpecialConditionComponent> DefaultSpecialConditions => new List<SpecialConditionComponent>()
        {
            new EnemyBoardingSpecialCondition(),
            new InjuredCrewSpecialCondition()
        };

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // This origin adds these as default special conditions instead, so that the player can disable them.
            scenarioParts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.VGE_TheGravship || part.def == DefOfs.ScenPartDefOf.VGE_ForcedInjuries);
        }
    }
}
