using RimWorld;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class DisableMechanoidSignalSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.DisableMechanoidSignal";

        // Claims its parts before any generic component (like "disable incidents") can
        public override int ImportPriority => 100;
        public override bool IsAvailable => ModsConfig.OdysseyActive;

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeDisableIncidentPart(DefOfs.IncidentDefOf.GiveQuest_MechanoidSignal));
        }
    }
}
