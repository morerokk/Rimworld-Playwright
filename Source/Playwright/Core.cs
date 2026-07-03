using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Utilities;
using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright
{
    public class Core : Mod
    {
        internal static Harmony Harmony;
        internal static Core Current;
        public static Settings Settings;

        public Core(ModContentPack content) : base(content)
        {
            Harmony = new Harmony("rokk.playwright");
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listingStandard = new Listing_Standard();
            listingStandard.Begin(inRect);

            listingStandard.CheckboxLabeled("Playwright.Settings.EnablePlaywrightButtonInMainMenu".Translate(), ref Settings.EnablePlaywrightButtonInMainMenu, "Playwright.Settings.EnablePlaywrightButtonInMainMenu.Help".Translate());
            listingStandard.CheckboxLabeled("Playwright.Settings.EnablePlaywrightButtonInScenarioSelect".Translate(), ref Settings.EnablePlaywrightButtonInScenarioSelect, "Playwright.Settings.EnablePlaywrightButtonInScenarioSelect.Help".Translate());
            listingStandard.CheckboxLabeled("Playwright.Settings.EnablePlaywrightButtonInScenarioEditor".Translate(), ref Settings.EnablePlaywrightButtonInScenarioEditor, "Playwright.Settings.EnablePlaywrightButtonInScenarioEditor.Help".Translate());
            listingStandard.Gap();
            listingStandard.CheckboxLabeled("Playwright.Settings.CategorizeItemSelectors".Translate(), ref Settings.CategorizeItemSelectors, "Playwright.Settings.CategorizeItemSelectors.Help".Translate());
            listingStandard.Gap();

            // Selector menu and cutoff
            Rect selectorRect = listingStandard.GetRect(30f);
            Rect checkboxRect = new Rect(selectorRect);
            checkboxRect.width *= 0.5f;
            Widgets.CheckboxLabeled(checkboxRect, "Playwright.Settings.EnableSearchableSelectorMenus".Translate(), ref Settings.EnableSearchableSelectorMenus, placeCheckboxNearText: true);
            if (Mouse.IsOver(checkboxRect))
            {
                TooltipHandler.TipRegion(checkboxRect, "Playwright.Settings.EnableSearchableSelectorMenus.Help".Translate());
            }

            Rect cutoffRect = new Rect(selectorRect);
            cutoffRect.width *= 0.5f;
            cutoffRect.x += checkboxRect.width;
            Widgets.TextFieldNumericLabeled(cutoffRect, "Playwright.Settings.SearchableSelectorMenuCutoff".Translate(), ref Settings.SearchableSelectorMenuCutoff, ref Settings.SearchableSelectorMenuCutoffBuffer);
            if (Mouse.IsOver(cutoffRect))
            {
                TooltipHandler.TipRegion(cutoffRect, "Playwright.Settings.SearchableSelectorMenuCutoff.Help".Translate());
            }

            listingStandard.Gap();
            listingStandard.CheckboxLabeled("Playwright.Settings.HideReplacedFactions".Translate(), ref Settings.HideReplacedFactions, "Playwright.Settings.HideReplacedFactions.Help".Translate());
            listingStandard.Gap();
            listingStandard.CheckboxLabeled("Playwright.Settings.HideDryadsInAnimals".Translate(), ref Settings.HideReplacedFactions, "Playwright.Settings.HideDryadsInAnimals.Help".Translate());
            listingStandard.Gap();

            // Make editor always accessible from options menu, in case the main menu playwright button is disabled or if some other mod completely redoes the main menu
            // Should ABSOLUTELY NOT be accessible from ingame mind you, there's an ideology editor in there that generates a new world
            if (Verse.Current.ProgramState == ProgramState.Entry)
            {
                if (listingStandard.ButtonText("Playwright.Settings.OpenPlaywrightButton".Translate(), "Playwright.Settings.OpenPlaywrightButton.Help", 0.25f))
                {
                    PlaywrightUtils.OpenPlaywrightWindow(false);
                }
            }

            listingStandard.Gap(48f);

            if (listingStandard.ButtonText("Playwright.Reset".Translate(), null, 0.25f))
            {
                Settings.ResetToDefaults();
            }

            listingStandard.End();
            base.DoSettingsWindowContents(inRect);
        }

        public override string SettingsCategory()
        {
            return "Playwright.ModTitle".Translate();
        }
    }
}
