using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Utilities
{
    /// <summary>
    /// Helpers for the "sell items" win conditions, such as which things and pawns can be chosen as something to sell.
    /// </summary>
    public static class SellItemsUtils
    {
        /// <summary>
        /// Whether a thing can be chosen as the item to sell.
        /// Currency (silver) is excluded: it is what traders pay with, so it can't really be "sold".
        /// </summary>
        public static bool IsSellableItem(ThingDef thingDef)
        {
            return thingDef != null
                && thingDef.category == ThingCategory.Item
                && thingDef != ThingDefOf.Silver;
        }

        /// <summary>
        /// Whether a pawn race can be chosen as the "item" to sell, e.g. Human for selling prisoners and slaves, or an animal species.
        /// </summary>
        public static bool IsSellablePawnRace(ThingDef thingDef)
        {
            return thingDef != null
                && thingDef.category == ThingCategory.Pawn
                && thingDef.race != null
                && (thingDef.race.Humanlike || thingDef.race.Animal)
                && !thingDef.race.IsMechanoid
                && !thingDef.race.IsAnomalyEntity;
        }

        public static bool IsSellable(ThingDef thingDef)
        {
            return IsSellableItem(thingDef) || IsSellablePawnRace(thingDef);
        }

        public static IEnumerable<ThingDef> GetSellableHumanlikeRaces()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(def => IsSellablePawnRace(def) && def.race.Humanlike)
                .OrderBy(def => def.label);
        }

        public static IEnumerable<ThingDef> GetSellableAnimalRaces()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(def => IsSellablePawnRace(def) && def.race.Animal)
                .OrderBy(def => def.label);
        }

        /// <summary>
        /// Float menu options to pick a pawn race to sell, split into a "people" and an "animals" submenu.
        /// </summary>
        public static List<FloatMenuOption> GetPawnRaceCategoryOptions(Action<ThingDef> onSelected)
        {
            return new List<FloatMenuOption>()
            {
                new FloatMenuOption("Playwright.Components.WinConditions.SellItems.CategoryPeople".Translate(), () =>
                {
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(MakeThingOptions(GetSellableHumanlikeRaces(), onSelected));
                }),
                new FloatMenuOption("Playwright.Components.WinConditions.SellItems.CategoryAnimals".Translate(), () =>
                {
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(MakeThingOptions(GetSellableAnimalRaces(), onSelected));
                })
            };
        }

        private static List<FloatMenuOption> MakeThingOptions(IEnumerable<ThingDef> things, Action<ThingDef> onSelected)
        {
            return things
                .Select(thing => new FloatMenuOption(thing.LabelCap, () =>
                {
                    SoundUtils.PlayClick();
                    onSelected(thing);
                }, thing.uiIcon, thing.uiIconColor))
                .ToList();
        }
    }
}
