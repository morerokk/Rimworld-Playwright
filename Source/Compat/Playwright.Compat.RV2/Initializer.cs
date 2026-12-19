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
            // Please note that this submod does literally nothing without RV2, in case you're afraid of "non-family friendly" content.
            // It literally does not exist unless you already have RV2 installed and enabled.
            ComponentRegistration.RegisterSpecialCondition(new ForcedQuirksSpecialCondition());
            ComponentRegistration.RegisterSpecialCondition(new ForcedDesignationsSpecialCondition());
            ComponentRegistration.RegisterWinCondition(new VoreWinCondition());

            new Harmony("rokk.playwright.compat.rv2").PatchAll();
        }
    }
}
