using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public abstract class NoFactionsExcept : ScenPart
    {
        public List<FactionDef> ExceptFactions = new List<FactionDef>();
        public abstract FactionRelationKind RelationKind { get; }
        protected abstract string SummaryIntro { get; }
        protected abstract string SummaryTag { get; }
        protected abstract string SummaryNoIntro { get; }
        protected abstract string HelpText { get; }

        protected virtual IEnumerable<FactionDef> GetAllowedFactions()
        {
            if (RelationKind == FactionRelationKind.Hostile)
            {
                return FactionUtils.GetDefaultEnemyFactions();
            }
            return FactionUtils.GetDefaultNeutralFactions();
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            int rows = ExceptFactions.Count + 4;
            Rect scenPartRect = listing.GetScenPartRect(this, RowHeight * rows);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, rows);

            // Faction selector
            if (Widgets.ButtonText(helper.NextRect(), "Playwright.ScenParts.NoFactionsExcept.Add".Translate()))
            {
                var floatMenuOptions = new List<FloatMenuOption>();
                var allowedFactions = GetAllowedFactions();
                foreach (FactionDef factionDef in allowedFactions)
                {
                    floatMenuOptions.Add(new FloatMenuOption(factionDef.LabelCap, () => ExceptFactions.Add(factionDef), factionDef.FactionIcon, factionDef.DefaultColor));
                }
                PlaywrightUtils.OpenFloatMenu(floatMenuOptions);
                SoundUtils.PlayClick();
            }

            Widgets.Label(helper.NextRect(), "Playwright.ScenParts.NoFactionsExcept.Factions".Translate());
            foreach (FactionDef factionDef in ExceptFactions.ToList())
            {
                Rect rect = helper.NextRect();
                if (helper.DrawListItemWithButton(rect, factionDef.LabelCap, deleteTex, SoundDefOf.Checkbox_TurnedOff, 0.4f))
                {
                    ExceptFactions.Remove(factionDef);
                }
            }

            helper.Skip(1);

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        protected override ScenPart CopyForEditingInner()
        {
            // The default copy is shallow, which would make the copy share its list with the original:
            // editing the copy in the scenario editor would then also change the original scenario.
            NoFactionsExcept copy = (NoFactionsExcept)base.CopyForEditingInner();
            copy.ExceptFactions = new List<FactionDef>(ExceptFactions ?? new List<FactionDef>());
            return copy;
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            if (ExceptFactions != null)
            {
                foreach (var item in ExceptFactions)
                {
                    hash = Gen.HashCombine(hash, item);
                }
            }
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref ExceptFactions, nameof(ExceptFactions), LookMode.Def);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Defs from mods that are no longer loaded come back as null
                ExceptFactions = ExceptFactions ?? new List<FactionDef>();
                ExceptFactions.RemoveAll(def => def == null);
            }
        }

        public override string Summary(Scenario scen)
        {
            if (ExceptFactions.Count == 0)
            {
                return SummaryNoIntro;
            }
            return ScenSummaryList.SummaryWithList(scen, SummaryTag, SummaryIntro);
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag)
            {
                foreach (FactionDef factionDef in ExceptFactions)
                {
                    yield return factionDef.LabelCap;
                }
            }
            yield break;
        }

        protected virtual void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow(HelpText));
        }
    }
}
