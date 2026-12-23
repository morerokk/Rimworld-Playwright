using RimWorld;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.SpecialConditions
{
    public class EnemyBoardingSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_VGE2_EnemyBoarding";
        public override bool HasHelp => true;

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            return playwright.Origin?.EffectiveArrivalMethod == PlayerPawnsArriveMethod.Gravship;
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // The part needs a Grav Engine on the starting map, it throws an error otherwise
            if (ScenPartUtils.GetArrivalMethod(scenarioParts) != PlayerPawnsArriveMethod.Gravship)
            {
                return;
            }
            scenarioParts.Add(ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.VGE_TheGravship));
        }
    }
}
