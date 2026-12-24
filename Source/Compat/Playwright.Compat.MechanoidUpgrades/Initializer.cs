using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.MechanoidUpgrades.Components.Extensions;
using Verse;

namespace Rokk.Playwright.Compat.MechanoidUpgrades
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterExtension<MechUpgradesExtension>();
        }
    }
}
