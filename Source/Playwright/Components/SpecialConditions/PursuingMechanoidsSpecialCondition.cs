using RimWorld;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class PursuingMechanoidsSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.PursuingMechanoids";
        public override bool IsAvailable => ModsConfig.OdysseyActive;
        public override bool HasHelp => true;

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakePursuingMechanoidsPart());
        }
    }
}
