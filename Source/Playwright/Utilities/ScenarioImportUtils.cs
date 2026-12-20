using RimWorld;
using Rokk.Playwright.Components.Origins;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Utilities
{
    public static class ScenarioImportUtils
    {
        /// <summary>
        /// A scenario that can be imported, with the group it's listed under (the mod it comes from, saved, or Workshop).
        /// </summary>
        public class ImportableScenario
        {
            public Scenario Scenario;
            public string Group;
            /// <summary>
            /// Groups are listed in this order: mods first, then saved scenarios, then Workshop scenarios.
            /// </summary>
            public int GroupOrder;

            public string Name => Scenario.name.NullOrEmpty() ? "-" : Scenario.name;
        }

        /// <summary>
        /// Every scenario that can be imported into a Playwright: scenarios from mods, saved scenarios and subscribed Workshop scenarios.
        /// Scenarios from the base game and its DLCs are left out, and so are scenarios that an origin (from Playwright or an addon) already covers.
        /// Sorted by group, then by name.
        /// </summary>
        public static List<ImportableScenario> GetImportableScenarios()
        {
            var result = new List<ImportableScenario>();
            List<string> coveredDefNames = new ImportOrigin().GetCoveredScenarioDefNames();

            foreach (ScenarioDef scenarioDef in DefDatabase<ScenarioDef>.AllDefs)
            {
                Scenario scenario = scenarioDef.scenario;
                if (scenario == null || !scenario.showInUI || !scenario.valid)
                {
                    continue;
                }
                if (scenarioDef.modContentPack == null || scenarioDef.modContentPack.IsOfficialMod || scenarioDef.modContentPack == Core.Current.Content)
                {
                    continue;
                }
                if (coveredDefNames.Contains(scenarioDef.defName))
                {
                    continue;
                }

                result.Add(new ImportableScenario()
                {
                    Scenario = scenario,
                    Group = scenarioDef.modContentPack.Name,
                    GroupOrder = 0
                });
            }

            foreach (Scenario scenario in ScenarioLister.ScenariosInCategory(ScenarioCategory.CustomLocal))
            {
                if (scenario != null && scenario.valid)
                {
                    result.Add(new ImportableScenario()
                    {
                        Scenario = scenario,
                        Group = "ScenariosCustom".Translate(),
                        GroupOrder = 1
                    });
                }
            }

            foreach (Scenario scenario in ScenarioLister.ScenariosInCategory(ScenarioCategory.SteamWorkshop))
            {
                if (scenario != null && scenario.valid && scenario.enabled)
                {
                    result.Add(new ImportableScenario()
                    {
                        Scenario = scenario,
                        Group = "ScenariosSteamWorkshop".Translate(),
                        GroupOrder = 2
                    });
                }
            }

            return result
                .OrderBy(entry => entry.GroupOrder)
                .ThenBy(entry => entry.Group)
                .ThenBy(entry => entry.Name)
                .ToList();
        }
    }
}
