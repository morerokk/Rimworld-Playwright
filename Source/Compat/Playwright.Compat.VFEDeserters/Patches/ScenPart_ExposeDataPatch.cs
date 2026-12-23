using HarmonyLib;
using RimWorld;
using Verse;
using VFED;

namespace Rokk.Playwright.Compat.VFEDeserters.Patches
{
    /// <summary>
    /// VFE Deserters never saves the starting visibility of its scenario part, so it would go back to 0 in any scenario that is saved to a file.
    /// The part doesn't have its own ExposeData, so this has to patch the base method.
    /// </summary>
    [HarmonyPatch(typeof(ScenPart), nameof(ScenPart.ExposeData))]
    public static class ScenPart_ExposeDataPatch
    {
        [HarmonyPostfix]
        static void Postfix(ScenPart __instance)
        {
            if (__instance is ScenPart_StartDeserting desertingPart)
            {
                Scribe_Values.Look(ref desertingPart.startingVisibility, "startingVisibility", 0);
            }
        }
    }
}
