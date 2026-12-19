using HarmonyLib;
using RimVore2;
using RimWorld;
using Rokk.Playwright.Compat.RV2.ScenParts;
using System;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.RV2.Patches
{
    /// <summary>
    /// RV2 calls ResolveVore exactly once when a vore ends (finished or released early).
    /// So here, let any vore win conditions in the current scenario know about it.
    /// </summary>
    /// I was literally paid to do this, don't give me that look
    [HarmonyPatch(typeof(PostVoreUtility), nameof(PostVoreUtility.ResolveVore))]
    public static class PostVoreUtility_ResolveVorePatch
    {
        [HarmonyPostfix]
        static void Postfix(VoreTrackerRecord record)
        {
            Scenario scenario = Find.Scenario;
            if (record == null || scenario == null || Current.ProgramState != ProgramState.Playing)
            {
                return;
            }

            foreach (WinCondition_Vore part in scenario.AllParts.OfType<WinCondition_Vore>())
            {
                try
                {
                    part.NotifyVoreResolved(record);
                }
                catch (Exception e)
                {
                    // Never let a win condition break RV2's own cleanup
                    Log.ErrorOnce($"[Playwright] Error while counting vore for win condition: {e}", 0x5256325F);
                }
            }
        }
    }
}
