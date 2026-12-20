using RimWorld;
using Rokk.Playwright.Compat.RV2.ScenParts;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.RV2.Components.WinConditions
{
    // I was literally paid to do this, don't give me that look
    public class VoreWinCondition : WinConditionComponent
    {
        public override string Id => "WinConditions.Compat_RV2_Vore";

        // Pre-filled when the win condition is first added in the designer.
        // Loading a saved playwright replaces this whole list (Scribe_Collections makes a new one), so it never leaks into saved settings.
        public List<VoreGoalEntry> Goals = new List<VoreGoalEntry>()
        {
            VoreGoalEntry.MakeDefault()
        };

        public override void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            if (winConditionContentListing.ButtonText("Playwright.Components.WinConditions.Compat_RV2_Vore.Add".Translate()))
            {
                Goals.Add(new VoreGoalEntry());
                SoundUtils.PlayAdd();
            }

            DoGoalsContents(winConditionContentListing);
        }

        private void DoGoalsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (VoreGoalEntry entry in Goals.ToList())
            {
                winConditionContentListing.GapLine();
                Rect deleteButtonRect = winConditionContentListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                Rect rect = winConditionContentListing.GetRect(35f);
                // UI divided into Count (Outcome) (Predator) (Prey), last 10% taken up by (DeleteButton)
                float colWidth = rect.width * 0.225f;

                Rect countRect = new Rect(rect);
                countRect.width = colWidth;
                Widgets.TextFieldNumericLabeled(countRect, "Playwright.Count".Translate(), ref entry.Count, ref entry.CountBuffer, 1);

                Rect goalRect = new Rect(rect);
                goalRect.width = colWidth;
                goalRect.x += colWidth;
                if (Widgets.ButtonText(goalRect, entry.Filter.GoalLabel))
                {
                    PlaywrightUtils.OpenFloatMenu(entry.Filter.GoalOptions());
                    SoundUtils.PlayClick();
                }
                TooltipHandler.TipRegion(goalRect, "Playwright.Components.WinConditions.Compat_RV2_Vore.Goal.Help".Translate());

                Rect predatorRect = new Rect(rect);
                predatorRect.width = colWidth;
                predatorRect.x += colWidth * 2;
                if (Widgets.ButtonText(predatorRect, entry.Filter.PredatorLabel))
                {
                    PlaywrightUtils.OpenFloatMenu(entry.Filter.PredatorOptions());
                    SoundUtils.PlayClick();
                }
                TooltipHandler.TipRegion(predatorRect, "Playwright.Components.WinConditions.Compat_RV2_Vore.Predator.Help".Translate());

                Rect preyRect = new Rect(rect);
                preyRect.width = colWidth;
                preyRect.x += colWidth * 3;
                if (Widgets.ButtonText(preyRect, entry.Filter.PreyLabel))
                {
                    PlaywrightUtils.OpenFloatMenu(entry.Filter.PreyOptions());
                    SoundUtils.PlayClick();
                }
                TooltipHandler.TipRegion(preyRect, "Playwright.Components.WinConditions.Compat_RV2_Vore.Prey.Help".Translate());

                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Goals.Remove(entry);
                    SoundUtils.PlayRemove();
                }

                winConditionContentListing.CheckboxLabeled("Playwright.Compat.RV2.VoreFilter.ExcludeColonyPrey".Translate(), ref entry.Filter.ExcludeColonyPrey, "Playwright.Compat.RV2.VoreFilter.ExcludeColonyPrey.Help".Translate());
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (VoreGoalEntry entry in Goals)
            {
                if (entry.Filter.HasNullDefs)
                {
                    continue;
                }
                scenarioParts.Add(WinCondition_Vore.MakeWinConditionVorePart(entry.Filter, entry.Count));
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaimEntries(this, Goals, context.RemainingOfDef<WinCondition_Vore>(DefOfs.ScenPartDefOf.Playwright_RV2_WinCondition_Vore), part =>
                part.Filter == null ? null : new VoreGoalEntry()
                {
                    // Copied, the imported part's filter may be shared with the original scenario
                    Filter = ScribeUtils.DeepCopy(part.Filter) ?? part.Filter,
                    Count = part.Amount,
                    CountBuffer = part.Amount.ToString()
                });
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Goals, nameof(Goals), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Goals ??= new List<VoreGoalEntry>();
                Goals.RemoveAll(g => g == null);
            }
        }

        public class VoreGoalEntry : IExposable
        {
            public VoreFilter Filter = new VoreFilter();
            public int Count = 10;
            public string CountBuffer = "10";

            public static VoreGoalEntry MakeDefault()
            {
                return new VoreGoalEntry()
                {
                    Count = 100,
                    CountBuffer = "100",
                    Filter = new VoreFilter()
                    {
                        GoalFilter = VoreGoalFilter.AnyFatal,
                        PredatorFilter = VorePawnFilter.Any,
                        PreyFilter = VorePawnFilter.Humanlike,
                        ExcludeColonyPrey = true
                    }
                };
            }

            public void ExposeData()
            {
                Scribe_Deep.Look(ref Filter, nameof(Filter));
                Scribe_Values.Look(ref Count, nameof(Count), 10);
                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    Filter ??= new VoreFilter();
                }
                CountBuffer = Count.ToString();
            }
        }
    }
}
