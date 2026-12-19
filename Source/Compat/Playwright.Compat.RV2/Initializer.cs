using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.RV2.Components.SpecialConditions;
using Verse;

namespace Rokk.Playwright.Compat.RV2
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterSpecialCondition(new ForcedQuirksSpecialCondition());
        }
    }
}
