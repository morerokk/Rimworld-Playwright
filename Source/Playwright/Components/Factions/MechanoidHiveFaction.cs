using RimWorld;
using System.Collections.Generic;

namespace Rokk.Playwright.Components.Factions
{
    public class MechanoidHiveFaction : FactionComponent
    {
        public const string ComponentId = "Factions.MechanoidHive";
        public override string Id => "Factions.MechanoidHive";

        public override FactionDef FactionDef => FactionDefOf.Mechanoid;

        public override HashSet<FactionRelationKind> AllowedDispositions => new HashSet<FactionRelationKind>()
        {
            FactionRelationKind.Hostile
        };

        public override bool AllowForcedDisposition => false;

        public override int SortOrder => 910;
    }
}
