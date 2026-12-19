using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Utilities
{
    /// <summary>
    /// Helper class to help categorize Things.
    /// This is primarily intended for the scenario editor, to help declutter the HUGE float menus when you select items to start with.
    /// </summary>
    public static class CategorizedThingUtils
    {
        /// <param name="filter">Optional extra condition that a thing must also meet, on top of being allowed in scenarios.</param>
        public static IEnumerable<ThingDef> GetItems(Func<ThingDef, bool> filter = null)
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(thing => IsAllowed(thing, filter));
        }

        /// <param name="filter">Optional extra condition that a thing must also meet, on top of being allowed in scenarios.</param>
        public static IEnumerable<ThingCategoryDef> GetRootCategories(Func<ThingDef, bool> filter = null)
        {
            return DefDatabase<ThingCategoryDef>.AllDefs
                .Where(category => category.parent != null && category.parent.defName == "Root")
                .Where(category => category.DescendantThingDefs.Any(thing => IsAllowed(thing, filter)));
        }

        /// <param name="filter">Optional extra condition that a thing must also meet, on top of being allowed in scenarios.</param>
        public static IEnumerable<ThingDef> GetThingDefsByCategory(ThingCategoryDef thingCategoryDef, Func<ThingDef, bool> filter = null)
        {
            return thingCategoryDef.DescendantThingDefs
                .Where(thing => IsAllowed(thing, filter));
        }

        /// <param name="filter">Optional extra condition that a thing must also meet, on top of being allowed in scenarios.</param>
        public static List<FloatMenuOption> GetItemCategoryOptions(Action<ThingDef> onSelected, Func<ThingDef, bool> filter = null)
        {
            var options = new List<FloatMenuOption>();
            foreach (ThingCategoryDef category in GetRootCategories(filter))
            {
                options.Add(new FloatMenuOption(category.LabelCap, () =>
                {
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(GetItemOptionsByCategory(category, onSelected, filter));
                }));
            }

            options.Add(new FloatMenuOption("Playwright.CategoryAll".Translate(), () =>
            {
                SoundUtils.PlayClick();
                PlaywrightUtils.OpenFloatMenu(GetItemOptionsAll(onSelected, filter));
            }));

            return options;
        }

        public static List<FloatMenuOption> GetItemOptionsByCategory(ThingCategoryDef category, Action<ThingDef> onSelected, Func<ThingDef, bool> filter = null)
        {
            var options = new List<FloatMenuOption>();
            foreach (ThingDef thing in GetThingDefsByCategory(category, filter))
            {
                options.Add(new FloatMenuOption(thing.LabelCap, () =>
                {
                    SoundUtils.PlayClick();
                    onSelected(thing);
                }, thing.uiIcon, thing.uiIconColor));
            }

            return options;
        }

        public static List<FloatMenuOption> GetItemOptionsAll(Action<ThingDef> onSelected, Func<ThingDef, bool> filter = null)
        {
            var options = new List<FloatMenuOption>();
            foreach (ThingDef thing in GetItems(filter))
            {
                options.Add(new FloatMenuOption(thing.LabelCap, () =>
                {
                    SoundUtils.PlayClick();
                    onSelected(thing);
                }, thing.uiIcon, thing.uiIconColor));
            }

            return options;
        }

        private static bool IsAllowed(ThingDef thingDef, Func<ThingDef, bool> filter)
        {
            return IsThingAllowedInScenarios(thingDef) && (filter == null || filter(thingDef));
        }

        public static bool IsThingAllowedInScenarios(ThingDef thingDef)
        {
            return (thingDef.category == ThingCategory.Item && thingDef.scatterableOnMapGen && !thingDef.destroyOnDrop)
                    || (thingDef.category == ThingCategory.Building && thingDef.Minifiable)
                    || (thingDef.defName == "ShipChunk"); // Specifically ship chunks are added by the default scenarios but can't be selected normally
        }
    }
}
