using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class ExtraItemsBoon : BoonComponent
    {
        public override string Id => "Boons.ExtraItems";

        public List<ExtraItemEntry> Items = new List<ExtraItemEntry>();

        private IEnumerable<ThingDef> PossibleThingDefs()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(thingDef => (thingDef.category == ThingCategory.Item && thingDef.scatterableOnMapGen && !thingDef.destroyOnDrop) || (thingDef.category == ThingCategory.Building && thingDef.Minifiable))
                .OrderBy(thingDef => thingDef.label);
        }

        // These names lmao
        private IEnumerable<ThingDef> PossibleStuffForThing(ThingDef thing)
        {
            return GenStuff.AllowedStuffsFor(thing)
                .OrderBy(thingDef => thingDef.label);
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.ExtraItems.Add".Translate()))
            {
                Items.Add(new ExtraItemEntry());
                SoundUtils.PlayAdd();
            }

            DoItemsContents(boonContentListing);
        }

        private void DoItemsContents(Listing_AutoFitVertical boonContentListing)
        {
            // Lots of stuff taken from ScenPart_ThingCount
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (ExtraItemEntry item in Items.ToList())
            {
                Rect rect = boonContentListing.GetRect(35f);
                // UI divided into Count (Thing) (Stuff) (Quality) each 24% wide, last 4% taken up by (DeleteButton)
                float colWidth = rect.width * 0.24f;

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
                        var options = CategorizedThingUtils.GetItemCategoryOptions((thingDef) => item.SetThing(thingDef));
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                    else
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef thingDef in PossibleThingDefs())
                        {
                            options.Add(new FloatMenuOption(thingDef.LabelCap, () => item.SetThing(thingDef), thingDef.uiIcon, thingDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }

                // Stuff (only if the Thing supports it)
                if (item.Thing?.MadeFromStuff == true)
                {
                    Rect stuffRect = new Rect(rect);
                    stuffRect.width = colWidth;
                    stuffRect.x += colWidth * 2;
                    if (Widgets.ButtonText(stuffRect, item.StuffLabel))
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef stuffThingDef in PossibleStuffForThing(item.Thing))
                        {
                            options.Add(new FloatMenuOption(stuffThingDef.LabelCap, () => item.Stuff = stuffThingDef, stuffThingDef.uiIcon, stuffThingDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }
                else
                {
                    item.Stuff = null;
                }

                // Quality (only if the Thing supports it)
                if (item.Thing?.HasComp(typeof(CompQuality)) == true)
                {
                    Rect qualityRect = new Rect(rect);
                    qualityRect.width = colWidth;
                    qualityRect.x += colWidth * 3;
                    if (Widgets.ButtonText(qualityRect, item.QualityLabel))
                    {
                        var options = new List<FloatMenuOption>()
                        {
                            new FloatMenuOption("Default".Translate().CapitalizeFirst(), () => item.Quality = null)
                        };
                        foreach (QualityCategory qualityCategory in QualityUtility.AllQualityCategories)
                        {
                            options.Add(new FloatMenuOption(qualityCategory.GetLabel().CapitalizeFirst(), () => item.Quality = qualityCategory));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }
                else
                {
                    item.Quality = null;
                }

                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.04f,
                    x = rect.x + colWidth * 4
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Items.Remove(item);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ExtraItemEntry item in Items)
            {
                if (item.Thing == null)
                {
                    Log.WarningOnce("[Playwright] Extra items boon: item thing was null", 595001);
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakeStartingThingDefinedPart(item.Thing, ScenPartUtils.GetValidStuffFor(item.Thing, item.Stuff), item.Count, item.Quality));
            }
        }

        // Goes last, so that boons that come with specific items (like the shuttle's chemfuel) get them first
        public override int ImportPriority => -100;

        public override bool TryImport(ScenarioImportContext context)
        {
            // A Custom origin takes the starting things itself
            if (context.Structure.Origin is CustomOrigin)
            {
                return false;
            }

            FieldInfo thingDefInfo = AccessTools.Field(typeof(ScenPart_StartingThing_Defined), "thingDef");
            FieldInfo stuffInfo = AccessTools.Field(typeof(ScenPart_StartingThing_Defined), "stuff");
            FieldInfo qualityInfo = AccessTools.Field(typeof(ScenPart_StartingThing_Defined), "quality");
            FieldInfo countInfo = AccessTools.Field(typeof(ScenPart_StartingThing_Defined), "count");
            return context.TryClaimEntries(this, Items, context.RemainingOfDef<ScenPart_StartingThing_Defined>(DefOfs.ScenPartDefOf.StartingThing_Defined), part =>
            {
                ThingDef thing = thingDefInfo.GetValue(part) as ThingDef;
                if (thing == null)
                {
                    return null;
                }
                int count = (int)countInfo.GetValue(part);
                return new ExtraItemEntry()
                {
                    Thing = thing,
                    Stuff = stuffInfo.GetValue(part) as ThingDef,
                    Quality = (QualityCategory?)qualityInfo.GetValue(part),
                    Count = count,
                    CountBuffer = count.ToString()
                };
            });
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Items, nameof(Items), LookMode.Deep);
        }

        public class ExtraItemEntry : IExposable
        {
            public ThingDef Thing;
            public ThingDef Stuff;
            public QualityCategory? Quality;
            /// <summary>
            /// If constructing an instance of this manually, set <see cref="CountBuffer"/> to <see cref="Count"/>.ToString() for the editor to work properly.
            /// </summary>
            public int Count = 1;
            /// <summary>
            /// If constructing an instance of this manually, set this to <see cref="Count"/>.ToString() for the editor to work properly.
            /// </summary>
            public string CountBuffer = "1";

            public string ThingLabel => Thing != null ? Thing.LabelCap.ToString() : "Playwright.SelectThing".Translate().ToString();
            public string StuffLabel => Stuff != null ? Stuff.LabelCap.ToString() : "Playwright.Components.Boons.ExtraItems.SelectStuff".Translate().ToString();
            public string QualityLabel => Quality != null ? Quality.Value.GetLabel().CapitalizeFirst() : "Default".Translate().CapitalizeFirst().ToString();

            /// <summary>
            /// Changes the thing, keeping the current stuff if the new thing can still be made from it, otherwise picking a default stuff.
            /// </summary>
            public void SetThing(ThingDef thing)
            {
                Thing = thing;
                Stuff = ScenPartUtils.GetValidStuffFor(thing, Stuff);
            }

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Thing, nameof(Thing));
                Scribe_Defs.Look(ref Stuff, nameof(Stuff));
                Scribe_Values.Look(ref Quality, nameof(Quality));
                Scribe_Values.Look(ref Count, nameof(Count));
                CountBuffer = Count.ToString();

                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    // Older saves (or a removed stuff mod) can have a stuffable thing without valid stuff
                    Stuff = ScenPartUtils.GetValidStuffFor(Thing, Stuff);
                }
            }
        }
    }
}
