using RimWorld;

namespace Rokk.Playwright.Components.Origins
{
    public class RichExplorerOrigin : OriginComponent
    {
        public override string Id => "Origins.RichExplorer";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.TheRichExplorer;
    }
}
