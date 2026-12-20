using RimWorld;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class ShuttleBoon : BoonComponent
    {
        public override string Id => "Boons.Shuttle";

        // Claims its parts before any generic component (like "disable incidents") can
        public override int ImportPriority => 100;
        public override bool IsAvailable => ModsConfig.OdysseyActive;

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeStartWithNonMinifiedThingPart(ThingDefOf.PassengerShuttle));
            scenarioParts.Add(ScenPartUtils.MakeStartingThingDefinedPart(ThingDefOf.Chemfuel, null, 400));
        }
    }
}
