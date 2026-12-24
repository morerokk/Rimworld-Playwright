using HarmonyLib;
using RimWorld;
using SaveOurShip2;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.Compat.SaveOurShip2
{
    /// <summary>
    /// Helpers for Save Our Ship 2's "start in space" scenario part. Its class is internal, so this all needs reflection.
    /// </summary>
    public static class StartInSpaceUtils
    {
        private static readonly Type PartType = AccessTools.TypeByName("SaveOurShip2.ScenPart_StartInSpace");
        private static readonly FieldInfo ShipField = AccessTools.Field(PartType, "spaceShipDef");
        private static readonly FieldInfo DamagedField = AccessTools.Field(PartType, "damageStart");
        private static readonly FieldInfo StartTypeField = AccessTools.Field(PartType, "startType");
        private static readonly MethodInfo IsShipUnlockedMethod = AccessTools.Method(PartType, "ShipUnlockedAsStartup");

        /// <summary>
        /// A placeholder ship, SoS2 picks a random one when the game starts.
        /// </summary>
        public static ShipDef RandomShip => DefDatabase<ShipDef>.GetNamed("0");

        /// <summary>
        /// The ships or stations that the player can choose, by the same rules as SoS2's own scenario part. Doesn't include <see cref="RandomShip"/>.
        /// </summary>
        public static List<ShipDef> GetShips(SpaceStartType startType)
        {
            ScenPart part = ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartInSpace);
            ShipDef randomShip = RandomShip;
            return DefDatabase<ShipDef>.AllDefs
                .Where(shipDef => shipDef != randomShip && (bool)IsShipUnlockedMethod.Invoke(part, new object[] { shipDef, ToShipStartFlags(startType) }))
                .OrderBy(shipDef => shipDef.label)
                .ToList();
        }

        public static ScenPart FindPart(IEnumerable<ScenPart> parts)
        {
            return parts.FirstOrDefault(part => part.def == DefOfs.ScenPartDefOf.StartInSpace);
        }

        public static ScenPart MakePart(SpaceStartType startType, ShipDef ship, bool damaged)
        {
            ScenPart part = ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartInSpace);
            StartTypeField.SetValue(part, ToShipStartFlags(startType));
            ShipField.SetValue(part, ship ?? RandomShip);
            DamagedField.SetValue(part, damaged);
            return part;
        }

        /// <summary>
        /// Returns null if the part has no valid start type.
        /// </summary>
        public static SpaceStartType? GetStartType(ScenPart part)
        {
            switch ((ShipStartFlags)StartTypeField.GetValue(part))
            {
                case ShipStartFlags.Ship:
                    return SpaceStartType.Ship;
                case ShipStartFlags.Station:
                    return SpaceStartType.Station;
                default:
                    return null;
            }
        }

        private static ShipStartFlags ToShipStartFlags(SpaceStartType startType)
        {
            return startType == SpaceStartType.Station ? ShipStartFlags.Station : ShipStartFlags.Ship;
        }

        public static ShipDef GetShip(ScenPart part)
        {
            return ShipField.GetValue(part) as ShipDef;
        }

        public static bool GetDamaged(ScenPart part)
        {
            return (bool)DamagedField.GetValue(part);
        }
    }
}
