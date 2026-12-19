using RimWorld;
using Verse;

namespace Rokk.Playwright.DefOfs
{
    [DefOf]
    public static class RoyalTitleDefOf
    {
        // Things that are in the base game but have not been added to a DefOf
        [MayRequireRoyalty]
        public static RoyalTitleDef Yeoman; // Is actually novice
    }
}
