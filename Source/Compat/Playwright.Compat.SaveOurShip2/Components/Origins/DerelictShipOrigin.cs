using RimWorld;
using SaveOurShip2;

namespace Rokk.Playwright.Compat.SaveOurShip2.Components.Origins
{
    public class DerelictShipOrigin : SpaceOrigin
    {
        public override string Id => "Origins.Compat_SoS2_DerelictShip";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.SoSDerelict;
        protected override ShipStartFlags StartType => ShipStartFlags.Ship;
    }
}
