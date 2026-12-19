using HarmonyLib;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.RV2.Components.SpecialConditions;
using Rokk.Playwright.Compat.RV2.Components.WinConditions;
using Verse;

namespace Rokk.Playwright.Compat.RV2
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterSpecialCondition(new ForcedQuirksSpecialCondition());
            ComponentRegistration.RegisterWinCondition(new VoreWinCondition());

            new Harmony("rokk.playwright.compat.rv2").PatchAll();
        }
    }
}
