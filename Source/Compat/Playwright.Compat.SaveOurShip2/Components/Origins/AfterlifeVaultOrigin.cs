using RimWorld;
using Rokk.Playwright.Components.Origins;

namespace Rokk.Playwright.Compat.SaveOurShip2.Components.Origins
{
    public class AfterlifeVaultOrigin : OriginComponent
    {
        public override string Id => "Origins.Compat_SoS2_AfterlifeVault";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.SoSAfterlifeVault;
        // The vault is generated in the middle of the starting map, and can't be combined with starting in space
        public override bool ReplacesStartingMap => true;
    }
}
