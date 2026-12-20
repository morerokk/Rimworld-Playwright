using RimWorld;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Compat.MortsCorporationFaction.Components.WinConditions
{
    public class PaperworkWinCondition : WinConditionComponent
    {
        public override string Id => "WinConditions.Compat_MF_Corporate_Paperwork";

        public int Amount = 5000;
        private string AmountBuffer = "5000";

        public override void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            base.DoSettingsContents(winConditionContentListing);
            // Paperwork count selector
            winConditionContentListing.Label("Playwright.Components.WinConditions.Compat_MF_Corporate_Paperwork.Amount".Translate());
            winConditionContentListing.IntEntry(ref Amount, ref AmountBuffer, min: 1);
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            base.MutateScenario(scenario, scenarioParts);
            scenarioParts.Add(ScenPartUtils.MakeWinConditionSellItemsToFactionPart(DefOfs.ThingDefOf.MF_CorporateCompletedPaperwork, DefOfs.FactionDefOf.MF_Corporation, Amount));
        }

        // Claims its part before the generic "sell items" win condition can
        public override int ImportPriority => 100;

        public override bool TryImport(ScenarioImportContext context)
        {
            foreach (WinCondition_SellItemsToFaction part in context.RemainingOfDef<WinCondition_SellItemsToFaction>(Playwright.DefOfs.ScenPartDefOf.Playwright_WinCondition_SellItemsToFaction))
            {
                if (part.Thing != DefOfs.ThingDefOf.MF_CorporateCompletedPaperwork || part.Faction != DefOfs.FactionDefOf.MF_Corporation)
                {
                    continue;
                }
                Amount = part.Amount;
                AmountBuffer = Amount.ToString();
                if (context.TryClaim(this))
                {
                    return true;
                }
            }
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Amount, nameof(Amount), 5000);
            AmountBuffer = Amount.ToString();
        }
    }
}
