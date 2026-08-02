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
            BodyPartRecord brainBodyPart = p.health.hediffSet.GetBrain();
            Hediff_Psylink hediff = (Hediff_Psylink)HediffMaker.MakeHediff(this.PsylinkHediff, p, brainBodyPart);

            // If you directly add a psylink hediff of X level, the pawn will only receive 1 psycast for that specific psylink level (so only Neuroquake for instance).
            // We have to give them a level 1 psylink, and then change the level on it
            // (This probably explains why shit was private access lol)
            int level = Mathf.RoundToInt(this.SeverityRange.RandomInRange);
            p.health.AddHediff(hediff, brainBodyPart, null, null);
            if (level > 1)
            {
                hediff.ChangeLevel(level - 1, false);
            }
        }

        public override bool CanCoexistWith(ScenPart other)
        {
            ForcedPsylinkLevel part = other as ForcedPsylinkLevel;
            return part == null || this.context != part.context;
        }
    }
}
