using RimWorld;

namespace Rokk.Playwright.Components.Origins
{
    public class CrashlandedOrigin : OriginComponent
    {
        public override string Id => "Origins.Crashlanded";
        public override ScenarioDef BasedOnScenario => RimWorld.ScenarioDefOf.Crashlanded;
    }
}
