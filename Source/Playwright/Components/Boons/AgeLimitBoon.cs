using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class AgeLimitBoon : BoonComponent
    {
        public override string Id => "Boons.AgeLimit";

        public IntRange AllowedAgeRange = new IntRange(15, 120);

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            boonContentListing.Label("Playwright.Components.Boons.AgeLimit.AllowedAgeRange".Translate());
            boonContentListing.IntRange(ref AllowedAgeRange, 15, 120);
            // Vanilla UI limited to 15-120 years.
            // While some modded races have completely different lifespans and the scenpart supports more than that too,
            // we follow vanilla limits to avoid UI issues if the scenario is edited later
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakePawnFilterAgePart(AllowedAgeRange));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart_PawnFilter_Age agePart = context.RemainingOfDef<ScenPart_PawnFilter_Age>(DefOfs.ScenPartDefOf.PawnFilter_Age).FirstOrDefault();
            if (agePart == null)
            {
                return false;
            }
            AllowedAgeRange = agePart.allowedAgeRange;
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref AllowedAgeRange, nameof(AllowedAgeRange), new IntRange(15, 120));
        }
    }
}
