using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;

using Verse;

namespace Rokk.Playwright.Components.WinConditions
{
    public class ConquestWinCondition : WinConditionComponent
    {
        public override string Id => "WinConditions.Conquest";

        public bool AllowAllies = true;
        public bool IgnoreOrbitalSettlements = false;

        public override void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            base.DoSettingsContents(winConditionContentListing);
            winConditionContentListing.CheckboxLabeled("Playwright.Components.WinConditions.Conquest.AllowAllies".Translate(), ref AllowAllies, "Playwright.Components.WinConditions.Conquest.AllowAllies.Help".Translate());
            if (PlaywrightUtils.AnySpaceLayersExist())
            {
                winConditionContentListing.CheckboxLabeled("Playwright.Components.WinConditions.Conquest.IgnoreOrbitalSettlements".Translate(), ref IgnoreOrbitalSettlements, "Playwright.Components.WinConditions.Conquest.IgnoreOrbitalSettlements.Help".Translate());
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            base.MutateScenario(scenario, scenarioParts);
            scenarioParts.Add(ScenPartUtils.MakeWinConditionConquestPart(AllowAllies, IgnoreOrbitalSettlements));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            WinCondition_Conquest part = context.RemainingOfDef<WinCondition_Conquest>(DefOfs.ScenPartDefOf.Playwright_WinCondition_Conquest).FirstOrDefault();
            if (part == null)
            {
                return false;
            }
            AllowAllies = part.AllowAllies;
            IgnoreOrbitalSettlements = part.IgnoreOrbitalSettlements;
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref AllowAllies, nameof(AllowAllies), true);
            Scribe_Values.Look(ref IgnoreOrbitalSettlements, nameof(IgnoreOrbitalSettlements), false);
        }
    }
}
