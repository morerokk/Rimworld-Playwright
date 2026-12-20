using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.Endling.Components.Boons
{
    public class EndlingsBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_Endling";

        // Claims its forced trait before the forced traits special condition can
        public override int ImportPriority => 100;

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeForcedTraitPart(DefOfs.TraitDefOf.Aelanna_Endling, 0, PawnGenerationContext.PlayerStarter, 1f));
        }
    }
}
