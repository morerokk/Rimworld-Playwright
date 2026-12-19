using RimVore2;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.RV2
{
    public static class DesignationUtils
    {
        public static IEnumerable<RV2DesignationDef> GetSelectableDesignations()
        {
            return DefDatabase<RV2DesignationDef>.AllDefs;
        }

        /// <summary>
        /// RV2's own labels ("Fatal", "Endo") are a bit vague out of context, so prefer our own label if we have one.
        /// </summary>
        public static string GetDesignationLabel(RV2DesignationDef designation)
        {
            string key = "Playwright.Compat.RV2.Designation." + designation.defName;
            if (key.CanTranslate())
            {
                return key.Translate();
            }
            return designation.LabelCap;
        }

        public static string GetStateLabel(bool enabled)
        {
            return (enabled ? "Playwright.Compat.RV2.Designation.State.On" : "Playwright.Compat.RV2.Designation.State.Off").Translate();
        }

        /// <summary>
        /// Manually sets the designation on the pawn, the same as the player clicking the designation toggle.
        /// The player can still change it afterwards. Quirks that block the designation still take priority.
        /// </summary>
        public static void TryForceDesignation(Pawn pawn, RV2DesignationDef designationDef, bool enabled)
        {
            if (pawn == null || designationDef == null || RV2Mod.RV2Component == null)
            {
                return;
            }

            // Avoid creating RV2 data for pawns that can never take part in vore (mechanoids, insects with no flesh, etc)
            if (!pawn.RaceProps.Humanlike && !pawn.RaceProps.Animal)
            {
                return;
            }

            PawnData pawnData = pawn.PawnData();
            if (pawnData?.Designations == null || !pawnData.Designations.TryGetValue(designationDef, out RV2Designation designation) || designation == null)
            {
                return;
            }

            designation.isSetManually = true;
            designation.enabledManual = enabled;
            VoreInteractionManager.Reset(pawn);
        }
    }
}
