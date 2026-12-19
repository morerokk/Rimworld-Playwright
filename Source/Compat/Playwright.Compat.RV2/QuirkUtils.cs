using RimVore2;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.RV2
{
    public static class QuirkUtils
    {
        /// <summary>
        /// All quirks that can be picked in the editor, grouped by their pool.
        /// Hidden quirks and pools are excluded, because RV2 doesn't show those to the player either.
        /// </summary>
        public static IEnumerable<(QuirkPoolDef pool, QuirkDef quirk)> GetSelectableQuirks()
        {
            return DefDatabase<QuirkPoolDef>.AllDefs
                .Where(pool => !pool.hidden && pool.quirks != null)
                .OrderBy(pool => pool.label)
                .SelectMany(pool => pool.quirks
                    .Where(quirk => quirk != null && !quirk.hidden)
                    .OrderBy(quirk => quirk.label)
                    .Select(quirk => (pool, quirk)));
        }

        public static string GetQuirkLabel(QuirkDef quirk)
        {
            QuirkPoolDef pool = quirk.GetPool();
            if (pool == null)
            {
                return quirk.LabelCap;
            }
            return pool.LabelCap + ": " + quirk.LabelCap;
        }

        /// <summary>
        /// Gives the pawn the quirk, replacing any other quirk from the same pool if it's a pick-one pool.
        /// Does nothing if the pawn can't have quirks (animals, quirks disabled in RV2's settings, etc).
        /// </summary>
        public static void TryForceQuirk(Pawn pawn, QuirkDef quirk)
        {
            if (pawn == null || quirk == null || RV2Mod.RV2Component == null)
            {
                return;
            }

            QuirkManager quirkManager = pawn.QuirkManager();
            if (quirkManager == null)
            {
                return;
            }

            // RV2 rolls quirks lazily on first access.
            // Adding a quirk before that happens would leave the pawn with only that one quirk, so here we make sure the regular quirks get rolled first.
            _ = quirkManager.ActiveQuirks;

            if (quirkManager.HasQuirk(quirk))
            {
                return;
            }

            if (!quirkManager.TryPostInitAddQuirk(quirk, out string reason))
            {
                Log.Message($"[Playwright] Could not force RV2 quirk {quirk.defName} on {pawn.LabelShort}: {reason}");
            }
        }
    }
}
