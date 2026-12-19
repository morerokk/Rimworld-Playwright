using Rokk.Playwright.Addons;
using Verse;

namespace Rokk.Playwright
{
    // Patch harmony stuff and load settings when the game is almost done loading.
    // Technically these worked in the mod (Core) constructor too, but that's a potential minefield.
    // (For example, defs aren't bound yet that early, so if we ever save defs in settings, it will silently not work)
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            Core.Harmony.PatchAllUncategorized();
            Core.Current = LoadedModManager.GetMod<Core>();
            Core.Settings = Core.Current.GetSettings<Settings>();

            // Our own ScenParts that can do more by themselves than the components that use them
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_FactionStartingGoodwill");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_ForcedImplant");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_ReplaceXenotype");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_ReplaceXenotypeWithCustom");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_ForcedPsylinkLevel");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_StartWithHonor");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_AdditionalUnwaveringChance");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_WinCondition_RoyalTitles");
            CompatibilityRegistration.RegisterAllowedCustomScenPart("Playwright_StartWithNonMinifiedThing");
        }
    }
}
