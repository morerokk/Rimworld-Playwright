using RimWorld;
using Rokk.Playwright.Components.Boons;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.RimCities.Components.Boons
{
    public class EliteColonistsBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_RimCities_EliteColonists";

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartElite));
        }
    }
}
