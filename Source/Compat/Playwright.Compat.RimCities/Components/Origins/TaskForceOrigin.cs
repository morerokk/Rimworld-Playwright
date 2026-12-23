using RimWorld;
using Rokk.Playwright.Compat.RimCities.Components.Boons;
using Rokk.Playwright.Compat.RimCities.Components.SpecialConditions;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using System.Collections.Generic;

namespace Rokk.Playwright.Compat.RimCities.Components.Origins
{
    public class TaskForceOrigin : OriginComponent
    {
        public override string Id => "Origins.Compat_RimCities_TaskForce";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.Siege_City_Citadel;
        public override List<BoonComponent> DefaultBoons => new List<BoonComponent>()
        {
            new EliteColonistsBoon(),
            StandardEquipmentBoon.FromScenario(BasedOnScenario.scenario)
        };
        public override List<SpecialConditionComponent> DefaultSpecialConditions => new List<SpecialConditionComponent>()
        {
            new StartInCitySpecialCondition() { CityType = StartInCitySpecialCondition.Citadel }
        };

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // This origin adds these as default components instead, so that the player can change them.
            scenarioParts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.StartCitadel
                || part.def == DefOfs.ScenPartDefOf.StartElite
                || part.def == DefOfs.ScenPartDefOf.StartEquipment);
        }
    }
}
