using RimWorld;
using Rokk.Playwright.Components.Boons;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Components.Origins
{
    public class MechanitorOrigin : OriginComponent
    {
        public override string Id => "Origins.Mechanitor";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.Mechanitor;
        public override bool IsAvailable => ModsConfig.BiotechActive;

        public override List<BoonComponent> DefaultBoons => new List<BoonComponent>()
        {
            new MechanoidsBoon()
            {
                MechKinds = new List<PawnKindDef>()
                {
                    DefOfs.PawnKindDefOf.Mech_Lifter,
                    DefOfs.PawnKindDefOf.Mech_Constructoid
                }
            }
        };

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // Remove mechanoids from scenario since a boon is auto-selected instead.
            var mechParts = scenarioParts
                .Where(part => part.def == DefOfs.ScenPartDefOf.StartingMech)
                .Cast<ScenPart_StartingMech>()
                .ToList();
            scenarioParts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.StartingMech);
        }
    }
}
