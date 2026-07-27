using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using Verse;

namespace Rokk.Playwright.Extensions
{
    public static class EnumExtensions
    {
        public static string Translate(this ScatterType scatterType)
        {
            return ("Playwright.ScatterType." + scatterType.ToString()).Translate();
        }

        public static string Translate(this PawnGenerationContext pawnGenerationContext, bool capitalize = true)
        {
            if (capitalize)
            {
                return ("PawnGenerationContext_" + pawnGenerationContext.ToString()).Translate().CapitalizeFirst();
            }
            else
            {
                return ("PawnGenerationContext_" + pawnGenerationContext.ToString()).Translate();
            }
        }

        public static string Translate(this PlayerPawnsArriveMethod playerPawnsArriveMethod)
        {
            return ("PlayerPawnsArriveMethod_" + playerPawnsArriveMethod.ToString()).Translate();
        }

        public static string Translate(this TechLevel techLevel, bool capitalize = true)
        {
            if (capitalize)
            {
                return ("TechLevel_" + techLevel.ToString()).Translate().CapitalizeFirst();
            }
            else
            {
                return ("TechLevel_" + techLevel.ToString()).Translate();
            }
        }

        public static string Translate(this PlaywrightWindow.Tabs tab)
        {
            return ("Playwright.Tabs." + tab.ToString()).Translate();
        }

        public static string Translate(this CustomOrigin.ConfigPageType configPageType)
        {
            return ("Playwright.Components.Origins.Custom.ConfigPageType." + configPageType.ToString()).Translate();
        }
    }
}
