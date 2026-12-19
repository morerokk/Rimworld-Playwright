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
    /// Sets an RV2 designation (predator, fatal prey, endo prey) to manually on/off for generated pawns.
    /// </summary>
    public class ForcedDesignation : ScenPart_PawnModifier
    {
        public RV2DesignationDef Designation;
        public bool Enabled = true;

        public string DesignationLabel => Designation != null ? DesignationUtils.GetDesignationLabel(Designation) : "Playwright.Compat.RV2.ScenParts.ForcedDesignation.Choose".Translate().ToString();

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Rect scenPartRect = listing.GetScenPartRect(this, RowHeight * 6);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 6);

            Rect designationRect = helper.NextRect();
            if (Widgets.ButtonText(designationRect, DesignationLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (RV2DesignationDef designationDef in DesignationUtils.GetSelectableDesignations())
                {
                    options.Add(new FloatMenuOption(DesignationUtils.GetDesignationLabel(designationDef), () => Designation = designationDef));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }
            if (Designation != null && !Designation.description.NullOrEmpty())
            {
                TooltipHandler.TipRegion(designationRect, Designation.description);
            }

            if (Widgets.ButtonText(helper.NextRect(), DesignationUtils.GetStateLabel(Enabled)))
            {
                Enabled = !Enabled;
                SoundUtils.PlayClick();
            }

            base.DoPawnModifierEditInterface(helper.NextRect(2));

            helper.Skip();

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.Compat.RV2.ScenParts.ForcedDesignation.Help".Translate()));
            }
        }

        public override string Summary(Scenario scen)
        {
            return "Playwright.Compat.RV2.ScenParts.ForcedDesignation.Summary".Translate(this.context.ToStringHuman(), this.chance.ToStringPercent(), DesignationLabel, DesignationUtils.GetStateLabel(Enabled)).CapitalizeFirst();
        }

        protected override void ModifyPawnPostGenerate(Pawn pawn, bool redressed)
        {
            DesignationUtils.TryForceDesignation(pawn, Designation, Enabled);
        }

        protected override void ModifyHideOffMapStartingPawnPostMapGenerate(Pawn pawn)
        {
            DesignationUtils.TryForceDesignation(pawn, Designation, Enabled);
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            // Two parts for the same designation and overlapping pawns would contradict each other
            ForcedDesignation part = other as ForcedDesignation;
            return part == null || this.Designation == null || this.Designation != part.Designation || !this.context.OverlapsWith(part.context);
        }

        public override bool HasNullDefs()
        {
            return base.HasNullDefs() || this.Designation == null;
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombine(hash, Designation);
            hash = Gen.HashCombineStruct(hash, Enabled);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Designation, nameof(Designation));
            Scribe_Values.Look(ref Enabled, nameof(Enabled), true);
        }

        public static ForcedDesignation MakeForcedDesignationPart(RV2DesignationDef designation, bool enabled, PawnGenerationContext context, float chance)
        {
            ForcedDesignation part = (ForcedDesignation)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.Playwright_RV2_ForcedDesignation);
            part.Designation = designation;
            part.Enabled = enabled;
            part.context = context;
            part.chance = chance;
            return part;
        }
    }
}
