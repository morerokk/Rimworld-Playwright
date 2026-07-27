using RimWorld;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class UnwaveringLoyaltySpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.UnwaveringLoyalty";

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeAdditionalUnwaveringChancePart(1f));
        }
    }
}
