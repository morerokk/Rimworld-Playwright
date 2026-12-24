using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.TabulaRasa.Components.Boons;
using Verse;

namespace Rokk.Playwright.Compat.TabulaRasa
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterBoon(new ReinforcementsBoon());
        }
    }
}
