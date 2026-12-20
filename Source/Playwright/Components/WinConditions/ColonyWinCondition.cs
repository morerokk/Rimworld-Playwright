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
    public class ColonyWinCondition : WinConditionComponent
    {
        public override string Id => "WinConditions.Colony";

        public int Colonists = 30;
        private string ColonistsBuffer = "30";

        public override void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            base.DoSettingsContents(winConditionContentListing);
            winConditionContentListing.IntEntry(ref Colonists, ref ColonistsBuffer, min: 1);
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            base.MutateScenario(scenario, scenarioParts);
            scenarioParts.Add(ScenPartUtils.MakeWinConditionColonyPart(Colonists));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            WinCondition_Colony part = context.RemainingOfDef<WinCondition_Colony>(DefOfs.ScenPartDefOf.Playwright_WinCondition_Colony).FirstOrDefault();
            if (part == null)
            {
                return false;
            }
            Colonists = part.Colonists;
            ColonistsBuffer = Colonists.ToString();
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Colonists, nameof(Colonists), 30);
            ColonistsBuffer = Colonists.ToString();
        }
    }
}
