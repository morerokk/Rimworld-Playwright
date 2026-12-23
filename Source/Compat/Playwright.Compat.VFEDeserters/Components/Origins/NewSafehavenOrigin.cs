using RimWorld;
using Rokk.Playwright.Compat.VFEDeserters.Components.SpecialConditions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.VFEDeserters.Components.Origins
{
    public class NewSafehavenOrigin : OriginComponent
    {
        public override string Id => "Origins.Compat_VFED_NewSafehaven";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.VFED_NewSafehaven;
        public override List<SpecialConditionComponent> DefaultSpecialConditions => new List<SpecialConditionComponent>()
        {
            DesertersSpecialCondition.FromScenario(BasedOnScenario.scenario)
        };

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // This origin adds this as a default special condition instead, so that the player can change it.
            scenarioParts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.VFED_StartDeserting);
        }
    }
}
