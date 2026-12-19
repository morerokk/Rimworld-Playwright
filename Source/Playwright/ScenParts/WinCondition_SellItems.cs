using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    /// <summary>
    /// Wins the game when the specified amount of the specified item is sold.
    /// Notifying this ScenPart that items have been traded with NotifyThingSoldToTrader() is handled in patches,
    /// check <see cref="Patches.Tradeable_ResolveTradePatches"/> and <see cref="PatchCheckers.WinConditionPatchChecker"/>.
    /// </summary>
    public class WinCondition_SellItems : ScenPart_WinCondition
    {
        public ThingDef Thing;
        public int Amount;
        private string AmountBuffer;

        public int AmountSold;

        protected virtual string ThingLabel => Thing != null ? Thing.LabelCap.ToString() : "-";

        protected virtual IEnumerable<ThingDef> PossibleThingDefs()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where((ThingDef d) => SellItemsUtils.IsSellable(d))
                .OrderBy((ThingDef d) => d.label);
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 4);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 4);

            if (Widgets.ButtonText(helper.NextRect(), ThingLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (ThingDef thing in PossibleThingDefs())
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

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag)
            {
                yield return WithProgress("Playwright.ScenParts.WinCondition_SellItems.Summary".Translate(Amount, ThingLabel));
            }
        }

        protected override string GetProgressText()
        {
            return FormatProgress(AmountSold, Amount);
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.WinCondition_SellItems.Help".Translate()));
        }

        /// <summary>
        /// Should be called by external patches when an item is sold to a trader.
        /// Lets this ScenPart know that something has been sold to a trader, so that we can trigger the win if necessary.
        /// </summary>
        public virtual void NotifyThingSoldToTrader(ThingDef thingDef, int count)
        {
            if (thingDef != this.Thing)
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
            WinCondition_SellItems part = other as WinCondition_SellItems;
            return part == null || part.Thing != this.Thing;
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
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Thing, nameof(Thing));
            Scribe_Values.Look(ref Amount, nameof(Amount));
            Scribe_Values.Look(ref AmountSold, nameof(AmountSold));
        }

        public override bool HasNullDefs()
        {
            return this.Thing == null;
        }
    }
}
