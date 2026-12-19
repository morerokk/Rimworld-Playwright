using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.VREAndroids.Components.Boons;
using Rokk.Playwright.Compat.VREAndroids.Components.Origins;
using Rokk.Playwright.Utilities;
using Verse;

namespace Rokk.Playwright.Compat.VREAndroids
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterOrigin(new AndroidsOrigin());
            ComponentRegistration.RegisterBoon(new AndroidsBoon());
            if (PlaywrightUtils.IsModActive("MortStrudel.CorporationFaction"))
            {
                // A new instance every time, so the default boon doesn't share its settings with every other use of it
                OriginDefaultsRegistration.RegisterDefaultBoon("Origins.Compat_MF_Corporate", () => new AndroidsBoon());
            }
        }
    }
}
