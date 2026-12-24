using RimWorld;
using RimWorld.Planet;
using Rokk.Playwright.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Utilities
{
    public static class PlaywrightUtils
    {
        public static string PlaywrightFolderPath => FolderUnderSaveData("Playwrights");
        public static string PlaywrightExtension => ".pwt";

        public static IEnumerable<FileInfo> AllPlaywrightFiles
        {
            get
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(PlaywrightFolderPath);
                if (!directoryInfo.Exists)
                {
                    directoryInfo.Create();
                }

                return directoryInfo.GetFiles()
                    .Where(file => file.Extension == PlaywrightExtension)
                    .OrderByDescending(file => file.LastWriteTime);
            }
        }

        private static string FolderUnderSaveData(string folderName)
        {
            string text = Path.Combine(GenFilePaths.SaveDataFolderPath, folderName);
            DirectoryInfo directoryInfo = new DirectoryInfo(text);
            if (!directoryInfo.Exists)
            {
                directoryInfo.Create();
            }
            return text;
        }

        /// <summary>
        /// Get just the scenario's summary (without leading description).
        /// </summary>
        public static string GetScenarioSummary(Scenario scenario)
        {
            string fullText = scenario.GetFullInformationText();
            if (fullText.StartsWith(scenario.description))
            {
                return fullText.Substring(scenario.description.Length).TrimStart();
            }
            return fullText;
        }

        /// <summary>
        /// Opens a selector menu.
        /// If no options are provided, adds an unselectable default option instead of throwing an error.
        /// </summary>
        public static void OpenFloatMenu(List<FloatMenuOption> options)
        {
            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("Playwright.NoFloatMenuOptions".Translate(), null));
            }

            if (Core.Settings.EnableSearchableSelectorMenus && options.Count > Core.Settings.SearchableSelectorMenuCutoff)
            {
                Find.WindowStack.Add(new SearchableSelectorWindow(options));
            }
            else
            {
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        /// <summary>
        /// Opens the game's Custom Xenotype editor window from anywhere.
        /// </summary>
        public static void OpenXenotypeEditorWindow()
        {
            var dialog = new Dialog_CreateXenotype_Playwright(-1, () =>
            {
                CharacterCardUtility.cachedCustomXenotypes = null;
                Messages.Message("Playwright.SavedXenotype".Translate(), MessageTypeDefOf.SilentInput, false);
            });
            Find.WindowStack.Add(dialog);
        }

        /// <summary>
        /// Opens an Ideology editor window from anywhere in the main menu.
        /// </summary>
        /// <remarks>
        /// This does some spooky stuff to make the ideoligion editor work without needing to be in the world menu.
        /// It's also a bit jank and insists on adding a harmless random default ideology (which isn't saved so shouldn't get in the way).
        /// Do NOT use this while the game is ingame, and don't use this from any location in the main menu that's past the Scenario Select screen.
        /// This is basically only safe anywhere in the main menu landing, the scenario select/edit pages or from the playwright editor.
        /// </remarks>
        public static void OpenIdeoligionEditor()
        {
            // Do NOT try this at home
            Current.ProgramState = ProgramState.Entry;
            Current.Game = new Game();
            Current.Game.InitData = new GameInitData();
            Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
            Find.Scenario.PreConfigure();
            Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
            List<FactionDef> list = new List<FactionDef> { FactionDefOf.PlayerColony };
            Current.Game.World = WorldGenerator.GenerateWorld(0.05f, "test", OverallRainfall.Normal, OverallTemperature.Normal, OverallPopulation.AlmostNone, LandmarkDensity.Sparse, list, 0f);
            Find.GameInitData.startingTile = 0;
            var page = new Page_ConfigureIdeo_Playwright();
            page.doCloseX = true;
            page.next = null;
            page.prev = null;
            Find.WindowStack.Add(page);
        }

        /// <summary>
        /// Open and returns a new Playwright designer window.
        /// </summary>
        /// <param name="canGoToNewColonyScreenAfterwards">
        /// Whether the player should be asked if they want to go to the new colony screen after creating their scenario.
        /// Should be false if you're opening the designer from another window (such as Mod Options).
        /// Should probably only be true if opened from the main menu or the scenario select screen.
        /// </param>
        /// <returns>The opened window.</returns>
        public static PlaywrightWindow OpenPlaywrightWindow(bool canGoToNewColonyScreenAfterwards = false)
        {
            var window = new PlaywrightWindow(canGoToNewColonyScreenAfterwards);
            Find.WindowStack.Add(window);
            return window;
        }

        /// <summary>
        /// Pawn kinds of modded races are often just called "colonist", so include the race if the label doesn't mention it.
        /// </summary>
        public static string GetPawnKindLabel(PawnKindDef kindDef)
        {
            string label = kindDef.LabelCap;
            if (kindDef.race == ThingDefOf.Human || label.IndexOf(kindDef.race.label, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return label;
            }
            return $"{label} ({kindDef.race.LabelCap})";
        }

        public static bool IsModActive(string modIdentifier)
        {
            return ModLister.GetActiveModWithIdentifier(modIdentifier, true)?.Active == true;
        }

        /// <summary>
        /// True if any planet layers in space exist, such as Odyssey's orbit layer.
        /// </summary>
        /// This is maybe a bit redundant, but it's paranoia for other mods that might add space-related features without requiring Odyssey.
        public static bool AnySpaceLayersExist()
        {
            return DefDatabase<PlanetLayerDef>.AllDefsListForReading.Any(def => def.isSpace);
        }
    }
}
