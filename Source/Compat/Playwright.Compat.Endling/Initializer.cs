using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.Endling.Components.Boons;
using Verse;

namespace Rokk.Playwright.Compat.Endling
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterBoon(new EndlingsBoon());
        }
    }
}
