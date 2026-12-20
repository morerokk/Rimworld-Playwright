using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.WinConditions
{
    public class SellItemsWinCondition : WinConditionComponent
    {
        public override string Id => "WinConditions.SellItems";

        public List<ItemEntry> Items = new List<ItemEntry>();

        private IEnumerable<ThingDef> PossibleThingDefs()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(thingDef => (CategorizedThingUtils.IsThingAllowedInScenarios(thingDef) && IsAllowedToSell(thingDef)) || SellItemsUtils.IsSellablePawnRace(thingDef))
                .OrderBy(thingDef => thingDef.label);
        }

        /// <summary>
        /// Extra filter for items: currency can't be sold.
        /// </summary>
        private static bool IsAllowedToSell(ThingDef thingDef)
        {
            return thingDef != ThingDefOf.Silver;
        }

        private IEnumerable<FactionDef> PossibleFactionDefs()
        {
            return FactionUtils.GetNotPermanentlyHostileFactions();
        }

        public override void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            if (winConditionContentListing.ButtonText("Playwright.Components.WinConditions.SellItems.Add".Translate()))
            {
                Items.Add(new ItemEntry());
                SoundUtils.PlayAdd();
            }

            DoItemsContents(winConditionContentListing);
        }

        private void DoItemsContents(Listing_AutoFitVertical winConditionContentListing)
        {
            // Lots of stuff taken from ScenPart_ThingCount
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (ItemEntry item in Items.ToList())
            {
                Rect deleteButtonRect = winConditionContentListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                Rect rect = winConditionContentListing.GetRect(35f);
                // UI divided into Count (Thing) (Faction) each 30% wide, last 10% taken up by (DeleteButton)
                float colWidth = rect.width * 0.3f;

                // Count
                Rect countRect = new Rect(rect);
                countRect.width = colWidth;
                Widgets.TextFieldNumericLabeled(countRect, "Playwright.Count".Translate(), ref item.Count, ref item.CountBuffer, 1);

                // Thing
                Rect thingRect = new Rect(rect);
                thingRect.width = colWidth;
                thingRect.x += colWidth;
                if (Widgets.ButtonText(thingRect, item.ThingLabel))
                {
                    if (Core.Settings.CategorizeItemSelectors)
                    {
                        var options = CategorizedThingUtils.GetItemCategoryOptions((thingDef) => item.Thing = thingDef, IsAllowedToSell);
                        // Pawns (prisoners, slaves, animals) can be sold too
                        options.InsertRange(options.Count - 1, SellItemsUtils.GetPawnRaceCategoryOptions((thingDef) => item.Thing = thingDef));
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                    else
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef thingDef in PossibleThingDefs())
                        {
                            options.Add(new FloatMenuOption(thingDef.LabelCap, () => item.Thing = thingDef, thingDef.uiIcon, thingDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }

                // Faction
                Rect factionRect = new Rect(rect);
                factionRect.width = colWidth;
                factionRect.x += colWidth * 2;
                if (Widgets.ButtonText(factionRect, item.FactionLabel))
                {
                    var options = new List<FloatMenuOption>
                    {
                        new FloatMenuOption("Playwright.Components.WinConditions.SellItems.AnyFaction".Translate(), () => item.Faction = null)
                    };

                    foreach (var factionDef in PossibleFactionDefs())
                    {
                        options.Add(new FloatMenuOption(factionDef.LabelCap, () => item.Faction = factionDef, factionDef.FactionIcon, factionDef.DefaultColor));
                    }
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(options);
                }

                // Delete button
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Items.Remove(item);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ItemEntry item in Items)
            {
                if (item.Thing == null)
                {
                    continue;
                }

                if (item.Faction != null)
                {
                    scenarioParts.Add(ScenPartUtils.MakeWinConditionSellItemsToFactionPart(item.Thing, item.Faction, item.Count));
                }
                else
                {
                    scenarioParts.Add(ScenPartUtils.MakeWinConditionSellItemsPart(item.Thing, item.Count));
                }
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            Items.Clear();
            int found = context.CollectEntries(this, Items, context.RemainingOfDef<WinCondition_SellItems>(DefOfs.ScenPartDefOf.Playwright_WinCondition_SellItems), part =>
                part.Thing == null ? null : new ItemEntry()
                {
                    Thing = part.Thing,
                    Count = part.Amount,
                    CountBuffer = part.Amount.ToString()
                });
            found += context.CollectEntries(this, Items, context.RemainingOfDef<WinCondition_SellItemsToFaction>(DefOfs.ScenPartDefOf.Playwright_WinCondition_SellItemsToFaction), part =>
                part.Thing == null || part.Faction == null ? null : new ItemEntry()
                {
                    Thing = part.Thing,
                    Faction = part.Faction,
                    Count = part.Amount,
                    CountBuffer = part.Amount.ToString()
                });
            return found > 0 && context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Items, nameof(Items), LookMode.Deep);
        }

        public class ItemEntry : IExposable
        {
            public ThingDef Thing;
            public FactionDef Faction;
            public int Count = 1;
            public string CountBuffer = "1";

            public string ThingLabel => Thing != null ? Thing.LabelCap.ToString() : "Playwright.SelectThing".Translate().ToString();
            public string FactionLabel => Faction != null ? Faction.LabelCap.ToString() : "Playwright.Components.WinConditions.SellItems.AnyFaction".Translate().ToString();

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Thing, nameof(Thing));
                Scribe_Defs.Look(ref Faction, nameof(Faction));
                Scribe_Values.Look(ref Count, nameof(Count));
                CountBuffer = Count.ToString();
            }
        }
    }
}
