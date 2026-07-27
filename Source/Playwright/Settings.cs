using Verse;

namespace Rokk.Playwright
{
    public class Settings : ModSettings
    {
        public bool EnablePlaywrightButtonInMainMenu = false;
        public bool EnablePlaywrightButtonInScenarioSelect = true;
        public bool EnablePlaywrightButtonInScenarioEditor = true;
        public bool CategorizeItemSelectors = true;
        public bool EnableSearchableSelectorMenus = true;
        public int SearchableSelectorMenuCutoff = 20;
        public string SearchableSelectorMenuCutoffBuffer = "20";
        public bool HideReplacedFactions = true;
        public bool HideDryadsInAnimals = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref EnablePlaywrightButtonInMainMenu, nameof(EnablePlaywrightButtonInMainMenu), false);
            Scribe_Values.Look(ref EnablePlaywrightButtonInScenarioSelect, nameof(EnablePlaywrightButtonInScenarioSelect), true);
            Scribe_Values.Look(ref EnablePlaywrightButtonInScenarioEditor, nameof(EnablePlaywrightButtonInScenarioEditor), true);
            Scribe_Values.Look(ref CategorizeItemSelectors, nameof(CategorizeItemSelectors), true);
            Scribe_Values.Look(ref EnableSearchableSelectorMenus, nameof(EnableSearchableSelectorMenus), true);
            Scribe_Values.Look(ref SearchableSelectorMenuCutoff, nameof(SearchableSelectorMenuCutoff), 20);
            Scribe_Values.Look(ref HideReplacedFactions, nameof(HideReplacedFactions), true);
            Scribe_Values.Look(ref HideDryadsInAnimals, nameof(HideDryadsInAnimals), true);

            SearchableSelectorMenuCutoffBuffer = SearchableSelectorMenuCutoff.ToString();
        }

        public void ResetToDefaults()
        {
            EnablePlaywrightButtonInMainMenu = false;
            EnablePlaywrightButtonInScenarioSelect = true;
            EnablePlaywrightButtonInScenarioEditor = true;
            CategorizeItemSelectors = true;
            EnableSearchableSelectorMenus = true;
            SearchableSelectorMenuCutoff = 20;
            HideReplacedFactions = true;
            HideDryadsInAnimals = true;

            SearchableSelectorMenuCutoffBuffer = SearchableSelectorMenuCutoff.ToString();
        }
    }
}
