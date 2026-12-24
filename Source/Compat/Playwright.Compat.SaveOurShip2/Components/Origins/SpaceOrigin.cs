using RimWorld;
using Rokk.Playwright.Compat.SaveOurShip2.Components.SpecialConditions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using SaveOurShip2;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Rokk.Playwright.Compat.SaveOurShip2.Components.Origins
{
    /// <summary>
    /// Base class for the origins that start in space.
    /// </summary>
    public abstract class SpaceOrigin : OriginComponent
    {
        // SoS2's descriptions start with "*Use scenario editor, edit mode to select (...)*", which doesn't apply to Playwright
        private static readonly Regex EditorNoteRegex = new Regex(@"^\s*\*[^*]*\*\s*", RegexOptions.Compiled);

        protected abstract ShipStartFlags StartType { get; }

        public override string DescriptionTranslated => EditorNoteRegex.Replace(base.DescriptionTranslated, "");

        public override List<SpecialConditionComponent> DefaultSpecialConditions => new List<SpecialConditionComponent>()
        {
            new StartInSpaceSpecialCondition() { StartType = StartType }
        };

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // This origin adds this as a default special condition instead, so that the player can change it.
            scenarioParts.RemoveAll(part => part.def == DefOfs.ScenPartDefOf.StartInSpace);
        }

        public override List<ScenPart> MatchImport(ScenarioImportContext context)
        {
            // Without the part that is removed above, the scenarios for ships and stations are the same
            ScenPart part = StartInSpaceUtils.FindPart(context.RemainingParts);
            if (part == null || StartInSpaceUtils.GetStartType(part) != StartType)
            {
                return null;
            }
            return base.MatchImport(context);
        }
    }
}
