using RimVore2;
using RimWorld;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.RV2.ScenParts
{
    /// <summary>
    /// Wins the game when the colony has finished enough vores matching the filter.
    /// Counted globally across the playthrough, see <see cref="Patches.PostVoreUtility_ResolveVorePatch"/>.
    /// </summary>
    /// I was literally paid to do this, don't give me that look
    public class WinCondition_Vore : ScenPart_WinCondition
    {
        public VoreFilter Filter = new VoreFilter();
        public int Amount = 10;
        private string AmountBuffer;

        public int AmountVored;

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 7);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 7);

            if (Widgets.ButtonText(helper.NextRect(), Filter.GoalLabel))
            {
                PlaywrightUtils.OpenFloatMenu(Filter.GoalOptions());
                SoundUtils.PlayClick();
            }
            if (Widgets.ButtonText(helper.NextRect(), Filter.PredatorLabel))
            {
                PlaywrightUtils.OpenFloatMenu(Filter.PredatorOptions());
                SoundUtils.PlayClick();
            }
            if (Widgets.ButtonText(helper.NextRect(), Filter.PreyLabel))
            {
                PlaywrightUtils.OpenFloatMenu(Filter.PreyOptions());
                SoundUtils.PlayClick();
            }
            Widgets.CheckboxLabeled(helper.NextRect(), "Playwright.Compat.RV2.VoreFilter.ExcludeColonyPrey".Translate(), ref Filter.ExcludeColonyPrey);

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
                yield return WithProgress(Filter.Describe(Amount)).CapitalizeFirst();
            }
        }

        protected override string GetProgressText()
        {
            return FormatProgress(AmountVored, Amount);
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.Compat.RV2.ScenParts.WinCondition_Vore.Help".Translate()));
        }

        /// <summary>
        /// Called by <see cref="Patches.PostVoreUtility_ResolveVorePatch"/> whenever RV2 finishes a vore.
        /// </summary>
        public virtual void NotifyVoreResolved(VoreTrackerRecord record)
        {
            if (Won || !Filter.Matches(record))
            {
                return;
            }

            AmountVored++;

            if (AmountVored >= Amount)
            {
                FadeOutAndWinGame(
                    GetWinTextKey("Playwright.Compat.RV2.ScenParts.WinCondition_Vore.WinIntro"),
                    GetWinTextKey("Playwright.Compat.RV2.ScenParts.WinCondition_Vore.WinEnding"),
                    GetWinTextKey("Playwright.Compat.RV2.ScenParts.WinCondition_Vore.WinColonists")
                );
            }
        }

        /// <summary>
        /// Picks the most specific translation key for the win text that exists, based on the outcome filter:
        /// <list type="bullet">
        /// <item>Specific outcome: "{baseKey}.Goal.{goal defName}", then "{baseKey}.Fatal" or "{baseKey}.NonFatal", then "{baseKey}"</item>
        /// <item>Any fatal / any non-fatal outcome: "{baseKey}.Fatal" or "{baseKey}.NonFatal", then "{baseKey}"</item>
        /// <item>Any outcome: "{baseKey}"</item>
        /// </list>
        /// </summary>
        protected virtual string GetWinTextKey(string baseKey)
        {
            var candidates = new List<string>();

            if (Filter.GoalFilter == VoreGoalFilter.Specific && Filter.Goal != null)
            {
                candidates.Add(baseKey + ".Goal." + Filter.Goal.defName);
                candidates.Add(baseKey + (Filter.Goal.IsLethal ? ".Fatal" : ".NonFatal"));
            }
            else if (Filter.GoalFilter == VoreGoalFilter.AnyFatal)
            {
                candidates.Add(baseKey + ".Fatal");
            }
            else if (Filter.GoalFilter == VoreGoalFilter.AnyNonFatal)
            {
                candidates.Add(baseKey + ".NonFatal");
            }

            foreach (string key in candidates)
            {
                if (key.CanTranslate())
                {
                    return key;
                }
            }
            return baseKey;
        }

        public override bool HasNullDefs()
        {
            return base.HasNullDefs() || Filter.HasNullDefs;
        }

        protected override ScenPart CopyForEditingInner()
        {
            // The default copy is shallow, which would make the copy share its filter with the original:
            // editing the copy in the scenario editor would then also change the original scenario.
            WinCondition_Vore copy = (WinCondition_Vore)base.CopyForEditingInner();
            copy.Filter = (Filter ?? new VoreFilter()).Copy();
            return copy;
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// (Progress towards a win condition is not a setting and is left out.)
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            if (Filter != null)
            {
                hash = Gen.HashCombineStruct(hash, Filter.GoalFilter);
                hash = Gen.HashCombine(hash, Filter.Goal);
                hash = Gen.HashCombineStruct(hash, Filter.PredatorFilter);
                hash = Gen.HashCombineStruct(hash, Filter.PreyFilter);
                hash = Gen.HashCombineStruct(hash, Filter.ExcludeColonyPrey);
            }
            hash = Gen.HashCombineInt(hash, Amount);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref Filter, nameof(Filter));
            Scribe_Values.Look(ref Amount, nameof(Amount), 10);
            Scribe_Values.Look(ref AmountVored, nameof(AmountVored));
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Filter ??= new VoreFilter();
            }
            AmountBuffer = Amount.ToString();
        }

        public static WinCondition_Vore MakeWinConditionVorePart(VoreFilter filter, int amount)
        {
            WinCondition_Vore part = (WinCondition_Vore)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.Playwright_RV2_WinCondition_Vore);
            part.Filter = filter.Copy();
            part.Amount = amount;
            part.AmountBuffer = amount.ToString();
            return part;
        }
    }
}
