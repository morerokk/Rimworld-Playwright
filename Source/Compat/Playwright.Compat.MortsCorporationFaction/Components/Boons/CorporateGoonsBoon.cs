using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Compat.MortsCorporationFaction.Components.Boons
{
    public class CorporateGoonsBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_MF_Corporate_Goons";

        private FactionDef Faction => DefOfs.FactionDefOf.MF_Corporation;
        public RoyalTitleDef RoyalTitle = DefOfs.RoyalTitleDefOf.MF_FullTimeEmployee;

        private string RoyalTitleLabel => RoyalTitle != null ? RoyalTitle.LabelCap.ToString() : "Playwright.Components.Boons.Novices.RoyalTitle.SelectTitle".Translate().ToString();

        private List<RoyalTitleDef> GetAllowedRoyalTitles()
        {
            return Faction.RoyalTitlesAwardableInSeniorityOrderForReading;
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            // Title selector
            boonContentListing.Label("Playwright.Components.Boons.Compat_MF_Corporate_Goons.RoyalTitle".Translate());
            if (boonContentListing.ButtonText(RoyalTitleLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (var royalTitleDef in GetAllowedRoyalTitles())
                {
                    options.Add(new FloatMenuOption(royalTitleDef.LabelCap, () => RoyalTitle = royalTitleDef));
                }
                PlaywrightUtils.OpenFloatMenu(options);
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            if (Faction == null || RoyalTitle == null)
            {
                return;
            }

            // Royal Title
            // Due to my own laziness, we're reusing the start with honor part which should work fine.
            // We tally up the required honor to get up to said title, and then just apply that amount of honor.
            var titles = GetAllowedRoyalTitles();
            if (titles.Count == 0)
            {
                throw new PlaywrightBuilderException("Playwright.Components.Boons.Compat_MF_Corporate_Goons.ErrorNoTitles".Translate());
            }
            int requiredHonor = 0;
            foreach (var title in titles)
            {
                requiredHonor += title.favorCost;
                if (title == RoyalTitle)
                {
                    break;
                }
            }
            scenarioParts.Add(ScenPartUtils.MakeStartWithHonorPart(Faction, requiredHonor, 1f, PawnGenerationContext.PlayerStarter, true));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref RoyalTitle, nameof(RoyalTitle));
        }
    }
}
