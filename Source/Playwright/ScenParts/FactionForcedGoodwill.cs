using RimWorld;
using Rokk.Playwright.UI;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public class FactionForcedGoodwill : FactionGoodwill
    {
        public override string Summary(Scenario scen)
        {
            return "Playwright.ScenParts.FactionForcedGoodwill.Summary".Translate(FactionToAffect?.label ?? "-", Goodwill);
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.FactionForcedGoodwill.Help".Translate()));
        }
    }
}
