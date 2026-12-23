using Cities;
using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.RimCities.Components.Boons
{
    /// <summary>
    /// Gives every starting colonist the same apparel and weapon.
    /// </summary>
    public class StandardEquipmentBoon : BoonComponent
    {
        private static readonly FieldInfo ThingDefField = AccessTools.Field(typeof(ScenPart_ThingCount), "thingDef");
        private static readonly FieldInfo StuffField = AccessTools.Field(typeof(ScenPart_ThingCount), "stuff");

        public override string Id => "Boons.Compat_RimCities_StandardEquipment";
        public override bool HasHelp => true;

        // RimCities ignores the count and quality of these
        public List<ExtraItemsBoon.ExtraItemEntry> Items = new List<ExtraItemsBoon.ExtraItemEntry>();

        private static bool IsWeapon(ThingDef thingDef)
        {
            return thingDef != null && thingDef.equipmentType != EquipmentType.None;
        }

        private IEnumerable<ThingDef> PossibleThingDefs(ExtraItemsBoon.ExtraItemEntry item)
        {
            // Pawns can only hold one weapon
            bool canPickWeapon = !Items.Any(otherItem => otherItem != item && IsWeapon(otherItem.Thing));
            return DefDatabase<ThingDef>.AllDefs
                .Where(thingDef => thingDef.category == ThingCategory.Item && thingDef.scatterableOnMapGen && !thingDef.destroyOnDrop)
                .Where(thingDef => thingDef.IsApparel || (canPickWeapon && IsWeapon(thingDef)))
                .OrderBy(thingDef => thingDef.label);
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.Compat_RimCities_StandardEquipment.Add".Translate()))
            {
                Items.Add(new ExtraItemsBoon.ExtraItemEntry());
                SoundUtils.PlayAdd();
            }

            foreach (ExtraItemsBoon.ExtraItemEntry item in Items.ToList())
            {
                Rect rect = boonContentListing.GetRect(35f);
                // UI divided into (Thing) (Stuff) each 48% wide, last 4% taken up by (DeleteButton)
                float colWidth = rect.width * 0.48f;

                // Thing
                Rect thingRect = new Rect(rect);
                thingRect.width = colWidth;
                if (Widgets.ButtonText(thingRect, item.ThingLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (ThingDef thingDef in PossibleThingDefs(item))
                    {
                        options.Add(new FloatMenuOption(thingDef.LabelCap, () => item.SetThing(thingDef), thingDef.uiIcon, thingDef.uiIconColor));
                    }
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(options);
                }

                // Stuff (only if the Thing supports it)
                if (item.Thing?.MadeFromStuff == true)
                {
                    Rect stuffRect = new Rect(rect);
                    stuffRect.width = colWidth;
                    stuffRect.x += colWidth;
                    if (Widgets.ButtonText(stuffRect, item.StuffLabel))
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef stuffDef in GenStuff.AllowedStuffsFor(item.Thing).OrderBy(stuffDef => stuffDef.label))
                        {
                            options.Add(new FloatMenuOption(stuffDef.LabelCap, () => item.Stuff = stuffDef, stuffDef.uiIcon, stuffDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }

                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.04f,
                    x = rect.x + colWidth * 2
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
                {
                    Items.Remove(item);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ExtraItemsBoon.ExtraItemEntry item in Items)
            {
                // Nothing selected yet
                if (item.Thing == null)
                {
                    continue;
                }
                ScenPart part = ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartEquipment);
                ThingDefField.SetValue(part, item.Thing);
                StuffField.SetValue(part, ScenPartUtils.GetValidStuffFor(item.Thing, item.Stuff));
                scenarioParts.Add(part);
            }
        }

        private static ExtraItemsBoon.ExtraItemEntry MakeEntry(ScenPart_Equipment part)
        {
            var thingDef = ThingDefField.GetValue(part) as ThingDef;
            if (thingDef == null)
            {
                return null;
            }
            return new ExtraItemsBoon.ExtraItemEntry()
            {
                Thing = thingDef,
                Stuff = StuffField.GetValue(part) as ThingDef
            };
        }

        /// <summary>
        /// Creates a boon with the equipment that the scenario gives to every colonist.
        /// </summary>
        public static StandardEquipmentBoon FromScenario(Scenario scenario)
        {
            return new StandardEquipmentBoon()
            {
                Items = scenario.AllParts
                    .OfType<ScenPart_Equipment>()
                    .Select(MakeEntry)
                    .Where(item => item != null)
                    .ToList()
            };
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaimEntries(this, Items, context.RemainingOfDef<ScenPart_Equipment>(DefOfs.ScenPartDefOf.StartEquipment), MakeEntry);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Items, nameof(Items), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Items = Items ?? new List<ExtraItemsBoon.ExtraItemEntry>();
            }
        }
    }
}
