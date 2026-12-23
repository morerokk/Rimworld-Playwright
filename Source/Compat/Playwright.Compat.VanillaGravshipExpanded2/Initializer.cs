using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.Origins;
using Rokk.Playwright.Compat.VanillaGravshipExpanded2.Components.SpecialConditions;
using Verse;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded2
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            // The starting ship is handled by the compatibility layer for Chapter 1, which Chapter 2 requires.
            ComponentRegistration.RegisterOrigin(new StrandedGravshipOrigin());
            ComponentRegistration.RegisterSpecialCondition(new EnemyBoardingSpecialCondition());
            ComponentRegistration.RegisterSpecialCondition(new InjuredCrewSpecialCondition());
        }
    }
}
