using RimWorld;
using SaveOurShip2;

namespace Rokk.Playwright.Compat.SaveOurShip2.Components.Origins
{
    public class SpaceStationOrigin : SpaceOrigin
    {
        public override string Id => "Origins.Compat_SoS2_SpaceStation";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.SoSDungeon;
        protected override ShipStartFlags StartType => ShipStartFlags.Station;
    }
}
