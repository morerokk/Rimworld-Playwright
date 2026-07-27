using Rokk.Playwright.Addons;
using Rokk.Playwright.Compat.ScenarioPawnsAndCorpses.Components.Boons;
using Rokk.Playwright.Compat.ScenarioPawnsAndCorpses.Components.SpecialConditions;
using Verse;

namespace Rokk.Playwright.Compat.ScenarioPawnsAndCorpses
{
    [StaticConstructorOnStartup]
    internal static class Initializer
    {
        static Initializer()
        {
            ComponentRegistration.RegisterBoon(new CorpsesBoon());
            ComponentRegistration.RegisterSpecialCondition(new ForcedBackstoriesSpecialCondition());
        }
    }
}
