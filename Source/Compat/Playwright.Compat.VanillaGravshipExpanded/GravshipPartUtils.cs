using RimWorld;
using System.Collections.Generic;
using System.Linq;
using VanillaGravshipExpanded;
using Verse;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded
{
    /// <summary>
    /// Helpers for the scenario part that lets the player choose a starting gravship.
    /// The ship itself is chosen on a page that this part adds to the start of the new colony screens.
    /// </summary>
    public static class GravshipPartUtils
    {
        /// <summary>
        /// The ship class that Chapter 1 uses, which always has ships to choose from.
        /// </summary>
        public const string DefaultShipClass = "Gravjumper";
        // Same amounts as Chapter 1's own scenario
        public const int DefaultAstrofuel = 100;
        public const int DefaultOxygen = 125;

        public static ScenPart_ChooseStartingGravship FindPart(IEnumerable<ScenPart> parts)
        {
            return parts.OfType<ScenPart_ChooseStartingGravship>().FirstOrDefault();
        }

        public static ScenPart_ChooseStartingGravship MakePart(string shipClass, float astrofuel, float oxygen)
        {
            var part = (ScenPart_ChooseStartingGravship)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.VGE_ChooseStartingGravship);
            // The page throws an error if there are no ships of the class (such as Chapter 2's gravships without Chapter 2)
            part.tag = GetShips(shipClass).Any() ? shipClass : DefaultShipClass;
            part.startingAstrofuel = astrofuel;
            part.startingOxygen = oxygen;
            return part;
        }

        /// <summary>
        /// All ship classes that have at least one ship, including ones added by other mods.
        /// </summary>
        public static List<string> GetShipClasses()
        {
            return DefDatabase<StartingGravshipDef>.AllDefs
                .SelectMany(shipDef => shipDef.gravshipTags)
                .Distinct()
                .ToList();
        }

        public static IEnumerable<StartingGravshipDef> GetShips(string shipClass)
        {
            return DefDatabase<StartingGravshipDef>.AllDefs
                .Where(shipDef => shipDef.gravshipTags.Contains(shipClass));
        }
    }
}
