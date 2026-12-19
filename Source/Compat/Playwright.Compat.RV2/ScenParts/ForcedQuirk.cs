using RimVore2;
using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.RV2.ScenParts
{
    /// <summary>
    /// Like ScenPart_ForcedTrait, but for RV2 quirks.
    /// </summary>
    public class ForcedQuirk : ScenPart_PawnModifier
    {
        public QuirkDef Quirk;

        public string QuirkLabel => Quirk != null ? QuirkUtils.GetQuirkLabel(Quirk) : "Playwright.Compat.RV2.ScenParts.ForcedQuirk.Choose".Translate().ToString();

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Rect scenPartRect = listing.GetScenPartRect(this, RowHeight * 5);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 5);

            if (Widgets.ButtonText(helper.NextRect(), QuirkLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (var (pool, quirk) in QuirkUtils.GetSelectableQuirks())
                {
                    options.Add(new FloatMenuOption(pool.LabelCap + ": " + quirk.LabelCap, () => Quirk = quirk));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            base.DoPawnModifierEditInterface(helper.NextRect(2));

            helper.Skip();

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.Compat.RV2.ScenParts.ForcedQuirk.Help".Translate()));
            }
        }

        public override string Summary(Scenario scen)
        {
            return "Playwright.Compat.RV2.ScenParts.ForcedQuirk.Summary".Translate(this.context.ToStringHuman(), this.chance.ToStringPercent(), QuirkLabel).CapitalizeFirst();
        }

        // Quirk validity depends on traits and backstories, so apply after the pawn is fully generated
        protected override void ModifyPawnPostGenerate(Pawn pawn, bool redressed)
        {
            QuirkUtils.TryForceQuirk(pawn, Quirk);
        }

        protected override void ModifyHideOffMapStartingPawnPostMapGenerate(Pawn pawn)
        {
            QuirkUtils.TryForceQuirk(pawn, Quirk);
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            ForcedQuirk part = other as ForcedQuirk;
            return part == null || this.Quirk == null || this.Quirk != part.Quirk || !this.context.OverlapsWith(part.context);
        }

        public override bool HasNullDefs()
        {
            return base.HasNullDefs() || this.Quirk == null;
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombine(hash, Quirk);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Quirk, nameof(Quirk));
        }

        public static ForcedQuirk MakeForcedQuirkPart(QuirkDef quirk, PawnGenerationContext context, float chance)
        {
            ForcedQuirk part = (ForcedQuirk)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.Playwright_RV2_ForcedQuirk);
            part.Quirk = quirk;
            part.context = context;
            part.chance = chance;
            return part;
        }
    }
}
