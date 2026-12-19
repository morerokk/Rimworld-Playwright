using RimWorld;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public abstract class FactionGoodwill : ScenPart
    {
        public FactionDef FactionToAffect;

        public int Goodwill = 0;

        protected virtual int MinGoodwill => -100;
        protected virtual int MaxGoodwill => 100;

        protected string FactionToAffectLabelText => FactionToAffect != null ? FactionToAffect.LabelCap.ToString() : "-";

        protected virtual IEnumerable<FactionDef> GetAllowedFactions()
        {
            return FactionUtils.GetAllNpcFactions()
                .Where(def => !def.permanentEnemy);
        }

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 5);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 5);

            // Faction selector
            if (Widgets.ButtonText(helper.NextRect(), FactionToAffectLabelText))
            {
                var floatMenuOptions = new List<FloatMenuOption>();
                var allowedFactions = GetAllowedFactions();
                foreach (FactionDef factionDef in allowedFactions)
                {
                    floatMenuOptions.Add(new FloatMenuOption(factionDef.LabelCap, () => FactionToAffect = factionDef, factionDef.FactionIcon, factionDef.DefaultColor));
                }
                PlaywrightUtils.OpenFloatMenu(floatMenuOptions);
            }

            helper.Skip(1);

            // Goodwill slider
            Goodwill = Mathf.FloorToInt(Widgets.HorizontalSlider(helper.NextRect(), Goodwill, MinGoodwill, MaxGoodwill, true, "Playwright.ScenParts.FactionGoodwill.Goodwill".Translate(), null, null, 1f));
            Widgets.Label(helper.NextRect(), Goodwill.ToString());

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        // Modify faction starting goodwill on world gen
        public override void PostWorldGenerate()
        {
            int targetGoodwill = Math.Clamp(Goodwill, -100, 100);

            List<Faction> factions = Find.FactionManager.AllFactionsListForReading
                .Where(f => f.def == FactionToAffect)
                .ToList();

            foreach (var faction in factions)
            {
                SetBaseGoodwillTo(faction, targetGoodwill);
            }
        }

        /// <summary>
        /// Sets the faction's base goodwill with the player to exactly <paramref name="targetGoodwill"/>.
        /// </summary>
        /// <remarks>
        /// TryAffectGoodwillWith adds a 25% bonus to changes that move goodwill towards the faction's natural goodwill,
        /// so a single call can overshoot the target. The correction that follows either moves away from natural goodwill (no bonus, so exact),
        /// or is so small that the bonus rounds to almost nothing, so this converges within a couple of steps.
        /// We go through TryAffectGoodwillWith rather than setting the value directly, so that relation kinds (hostile/neutral/ally) get updated properly.
        /// Base goodwill is used rather than GoodwillWith, because the latter is capped by goodwill situations (e.g. ideology) and may never reach the target.
        /// </remarks>
        protected static void SetBaseGoodwillTo(Faction faction, int targetGoodwill)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int difference = targetGoodwill - faction.BaseGoodwillWith(Faction.OfPlayer);
                if (difference == 0)
                {
                    return;
                }

                int before = faction.BaseGoodwillWith(Faction.OfPlayer);
                if (!faction.TryAffectGoodwillWith(Faction.OfPlayer, difference, false, false) || faction.BaseGoodwillWith(Faction.OfPlayer) == before)
                {
                    // Goodwill can't be changed for this faction (e.g. permanent enemy, or locked by a quest)
                    return;
                }
            }
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombine(hash, FactionToAffect);
            hash = Gen.HashCombineInt(hash, Goodwill);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref FactionToAffect, nameof(FactionToAffect));
            Scribe_Values.Look(ref Goodwill, nameof(Goodwill), 0, false);
        }

        public override bool HasNullDefs()
        {
            return FactionToAffect == null;
        }

        public abstract override string Summary(Scenario scen);
        protected abstract void DoHelpButton();
    }
}
