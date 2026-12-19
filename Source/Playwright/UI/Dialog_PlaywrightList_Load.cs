using RimWorld;
using Rokk.Playwright.Components;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.UI
{
    public class Dialog_PlaywrightList_Load : Dialog_PlaywrightFileList
    {
        private Action<PlaywrightStructure> StructureCallback;

        public Dialog_PlaywrightList_Load(Action<PlaywrightStructure> structureCallback)
        {
            StructureCallback = structureCallback;
            interactButLabel = "LoadGameButton".Translate();
            deleteTipKey = "Playwright.DeleteTip";
        }

        protected override void DoFileInteraction(string fileName)
        {
            string filePath = PlaywrightUtils.PlaywrightFolderPath + "/" + fileName + PlaywrightUtils.PlaywrightExtension;
            PreLoadUtility.CheckVersionAndLoad(filePath, ScribeMetaHeaderUtility.ScribeHeaderMode.None, () =>
            {
                if (TryLoadPlaywright(filePath, out PlaywrightStructure playwright))
                {
                    StructureCallback(playwright);
                }
                Close();
            });
        }

        private static bool TryLoadPlaywright(string filePath, out PlaywrightStructure Playwright)
        {
            Playwright = null;
            try
            {
                Log.Message("[Playwright] Trying to load playwright at path: " + filePath);
                Scribe.loader.InitLoading(filePath);
                try
                {
                    ScribeMetaHeaderUtility.LoadGameDataHeader(ScribeMetaHeaderUtility.ScribeHeaderMode.None, true);
                    Scribe_Deep.Look(ref Playwright, nameof(Playwright));
                    Scribe.loader.FinalizeLoading();
                }
                catch
                {
                    Scribe.ForceStop();
                    throw;
                }
            }
            catch (Exception ex)
            {
                Log.Error("[Playwright] Error loading saved playwright: " + ex.Message + ex.StackTrace);
                Playwright = null;
                Scribe.ForceStop();
            }

            if (Playwright != null)
            {
                List<PlaywrightComponent> unavailableComponents = Playwright.GetUnavailableComponents();
                if (unavailableComponents.Count > 0 || Playwright.MissingComponentsOnLoad > 0)
                {
                    List<string> unavailableLines = unavailableComponents.Select(c => $"{c.NameTranslated} ({c.Id})").ToList();
                    if (unavailableComponents.Count > 0)
                    {
                        string unavailableSummary = string.Join(',', unavailableComponents.Select(c => c.Id));
                        Log.Warning($"[Playwright] One or more components are currently unavailable after loading saved Playwright {filePath} and have been removed: {unavailableSummary}");
                        Playwright.ClearUnavailableComponents();
                    }

                    // Components from mods that aren't loaded anymore were already stripped during loading, we only know how many there were.
                    if (Playwright.MissingComponentsOnLoad > 0)
                    {
                        unavailableLines.Add("Playwright.WarningComponentsMissingMods".Translate(Playwright.MissingComponentsOnLoad));
                    }

                    string unavailableSummaryReadable = string.Join("\r\n", unavailableLines);
                    Find.WindowStack.Add(new InfoPopupWindow("Playwright.WarningComponentsUnavailable".Translate(unavailableSummaryReadable)));
                }
            }

            return Playwright != null;
        }
    }
}
