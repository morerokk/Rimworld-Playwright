using HarmonyLib;
using RimWorld;
using Rokk.Playwright.UI;
using System.Reflection;

using UnityEngine;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    // Much of this is copied from ScenPart_ForcedHediff.
    // The psylink hediff doesn't have scenarioCanAdd, and the float range slider is not suitable for the int-based levels of psylinks
    public class ForcedPsylinkLevel : ScenPart_PawnModifier
    {
        public HediffDef PsylinkHediff => HediffDefOf.PsychicAmplifier;

        public FloatRange SeverityRange = new FloatRange(1f, 1f);

        protected virtual float MaxSeverity
        {
            get
            {
                return PsylinkHediff.maxSeverity;
            }
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Rect scenPartRect = listing.GetScenPartRect(this, RowHeight * 6);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 6);
            Widgets.FloatRange(helper.NextRect(2), listing.CurHeight.GetHashCode(), ref this.SeverityRange, 0f, this.MaxSeverity, "ConfigurableSeverity", ToStringStyle.FloatTwo, 0f, GameFont.Small, null, 1f);
            base.DoPawnModifierEditInterface(helper.NextRect(2));

            helper.Skip(1);

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.ForcedPsylinkLevel.Help".Translate()));
            }
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombineStruct(hash, SeverityRange);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref this.SeverityRange, nameof(SeverityRange), default(FloatRange), false);
        }

        public override string Summary(Scenario scen)
        {
            string levelRange = SeverityRange.min.ToString();
            if (SeverityRange.min != SeverityRange.max)
            {
                levelRange += "-" + SeverityRange.max.ToString();
            }
            return "Playwright.ScenParts.ForcedPsylinkLevel.Summary".Translate(this.context.ToStringHuman(), this.chance.ToStringPercent(), levelRange).CapitalizeFirst();
        }

        protected override void ModifyNewPawn(Pawn p)
        {
            this.AddHediff(p);
        }

        protected override void ModifyHideOffMapStartingPawnPostMapGenerate(Pawn p)
        {
            this.AddHediff(p);
        }

        protected virtual void AddHediff(Pawn p)
        {
            // Roll a whole level, every level in the range being equally likely.
            // (Rounding a random float would give the two outermost levels only half the chance of the others.)
            int minLevel = Mathf.Max(1, Mathf.RoundToInt(this.SeverityRange.min));
            int maxLevel = Mathf.Clamp(Mathf.RoundToInt(this.SeverityRange.max), minLevel, Mathf.RoundToInt(this.MaxSeverity));
            int targetLevel = Rand.RangeInclusive(minLevel, maxLevel);

            // The pawn may already have a psylink, e.g. from a royal title that was assigned during generation.
            // Adding a second psylink hediff would just get merged into the existing one, so upgrade the existing one instead.
            // If the pawn's own psylink is already at or above the forced level, leave it alone (levels don't stack).
            Hediff_Psylink hediff = p.GetMainPsylinkSource();
            if (hediff == null)
            {
                // If you directly add a psylink hediff of X level, the pawn will only receive 1 psycast for that specific psylink level (so only Neuroquake for instance).
                // We have to give them a level 1 psylink, and then change the level on it
                // (This probably explains why shit was private access lol)
                BodyPartRecord brainBodyPart = p.health.hediffSet.GetBrain();
                hediff = (Hediff_Psylink)HediffMaker.MakeHediff(this.PsylinkHediff, p, brainBodyPart);
                p.health.AddHediff(hediff, brainBodyPart, null, null);
            }

            if (hediff.level < targetLevel)
            {
                // ChangeLevel grants the psycasts of every level in between, not just the final one
                hediff.ChangeLevel(targetLevel - hediff.level, false);
            }
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            ForcedPsylinkLevel part = other as ForcedPsylinkLevel;
            return part == null || this.context != part.context;
        }
    }
}
