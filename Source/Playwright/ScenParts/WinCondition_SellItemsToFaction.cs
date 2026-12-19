using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    /// <summary>
    /// Wins the game when the specified amount of the specified item is sold to the specified faction.
    /// </summary>
    public class WinCondition_SellItemsToFaction : ScenPart_WinCondition
    {
        public ThingDef Thing;
        public int Amount;
        private string AmountBuffer;
        public FactionDef Faction;

        public int AmountSold;

        protected virtual string ThingLabel => Thing != null ? Thing.LabelCap.ToString() : "-";
        protected virtual string FactionLabel => Faction != null ? Faction.LabelCap.ToString() : "-";

        protected virtual IEnumerable<ThingDef> PossibleThingDefs()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where((ThingDef d) => SellItemsUtils.IsSellable(d))
                .OrderBy((ThingDef d) => d.label);
        }

        protected virtual IEnumerable<FactionDef> PossibleFactionDefs()
        {
            return FactionUtils.GetNotPermanentlyHostileFactions();
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 7);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 7);

            if (Widgets.ButtonText(helper.NextRect(), ThingLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (var thing in PossibleThingDefs())
                {
                    options.Add(new FloatMenuOption(thing.LabelCap, () => Thing = thing, thing.uiIcon, thing.uiIconColor));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            Widgets.IntEntry(helper.NextRect(), ref Amount, ref AmountBuffer);
            if (Amount < 1)
            {
                Amount = 1;
                AmountBuffer = "1";
            }

            helper.Skip(1);

            Widgets.Label(helper.NextRect(), "Faction".Translate());
            if (Widgets.ButtonText(helper.NextRect(), FactionLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (var faction in PossibleFactionDefs())
                {
                    options.Add(new FloatMenuOption(faction.LabelCap, () => Faction = faction, faction.FactionIcon, faction.DefaultColor));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            helper.Skip(1);

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag)
            {
                yield return WithProgress("Playwright.ScenParts.WinCondition_SellItemsToFaction.Summary".Translate(Amount, ThingLabel, FactionLabel));
            }
        }

        protected override string GetProgressText()
        {
            return FormatProgress(AmountSold, Amount);
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.WinCondition_SellItemsToFaction.Help".Translate()));
        }

        /// <summary>
        /// Should be called by external patches when an item is sold to a trader.
        /// Lets this ScenPart know that something has been sold to a trader, so that we can trigger the win if necessary.
        /// </summary>
        public virtual void NotifyThingSoldToTrader(ThingDef thingDef, int count, Faction faction)
        {
            if (thingDef != this.Thing)
            {
                return;
            }

            if (faction.def != this.Faction)
            {
                return;
            }

            AmountSold += count;

            if (!Won && AmountSold >= Amount)
            {
                FadeOutAndWinGame(
                    "Playwright.ScenParts.WinCondition_SellItems.WinIntro",
                    "Playwright.ScenParts.WinCondition_SellItems.WinEnding",
                    "Playwright.ScenParts.WinCondition_SellItems.WinColonists"
                );
            }
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            WinCondition_SellItemsToFaction part = other as WinCondition_SellItemsToFaction;
            return part == null || part.Thing != this.Thing || part.Faction != this.Faction;
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// (Progress towards a win condition is not a setting and is left out.)
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombine(hash, Thing);
            hash = Gen.HashCombineInt(hash, Amount);
            hash = Gen.HashCombine(hash, Faction);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Thing, nameof(Thing));
            Scribe_Values.Look(ref Amount, nameof(Amount));
            Scribe_Values.Look(ref AmountSold, nameof(AmountSold));
            Scribe_Defs.Look(ref Faction, nameof(Faction));
        }

        public override bool HasNullDefs()
        {
            return this.Thing == null || this.Faction == null;
        }
    }
}
