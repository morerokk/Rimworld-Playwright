using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.SaveOurShip2.Components.Origins;
using Rokk.Playwright.Compat.SaveOurShip2.Components.SpecialConditions;
using Verse;

namespace Rokk.Playwright.Compat.SaveOurShip2
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterOrigin(new DerelictShipOrigin());
            ComponentRegistration.RegisterOrigin(new SpaceStationOrigin());
            ComponentRegistration.RegisterOrigin(new AfterlifeVaultOrigin());
            ComponentRegistration.RegisterSpecialCondition(new StartInSpaceSpecialCondition());
        }
    }
}
