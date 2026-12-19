using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public class RemoveFaction : ScenPart
    {
        public FactionDef Faction;

        protected string FactionLabelText => Faction != null ? Faction.LabelCap.ToString() : "-";

        public string SummaryTag => "Playwright_RemoveFaction";

        protected virtual IEnumerable<FactionDef> GetAllowedFactions()
        {
            return FactionUtils.GetAllNpcFactions();
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 3);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 3);

            // Faction selector
            if (Widgets.ButtonText(helper.NextRect(), FactionLabelText))
            {
                var floatMenuOptions = new List<FloatMenuOption>();
                var allowedFactions = GetAllowedFactions();
                foreach (FactionDef factionDef in allowedFactions)
                {
                    floatMenuOptions.Add(new FloatMenuOption(factionDef.LabelCap, () => Faction = factionDef, factionDef.FactionIcon, factionDef.DefaultColor));
                }
                PlaywrightUtils.OpenFloatMenu(floatMenuOptions);
            }

            helper.Skip(1);

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.RemoveFaction.Help".Translate()));
            }
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombine(hash, Faction);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Faction, nameof(Faction));
        }

        public override string Summary(Scenario scen)
        {
            return ScenSummaryList.SummaryWithList(scen, SummaryTag, "Playwright.ScenParts.RemoveFaction.SummaryIntro".Translate());
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag && Faction != null)
            {
                yield return Faction.LabelCap.CapitalizeFirst();
            }
        }

        public override bool HasNullDefs()
        {
            return this.Faction == null;
        }
    }
}
