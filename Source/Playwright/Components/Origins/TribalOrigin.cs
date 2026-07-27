using RimWorld;

namespace Rokk.Playwright.Components.Origins
{
    public class TribalOrigin : OriginComponent
    {
        public override string Id => "Origins.Tribal";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.LostTribe;
    }
}
