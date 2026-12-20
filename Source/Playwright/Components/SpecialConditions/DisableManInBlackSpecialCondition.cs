using RimWorld;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class DisableManInBlackSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.DisableManInBlack";

        // Claims its parts before any generic component (like "disable incidents") can
        public override int ImportPriority => 100;

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeDisableIncidentPart(DefOfs.IncidentDefOf.StrangerInBlackJoin));
        }
    }
}
