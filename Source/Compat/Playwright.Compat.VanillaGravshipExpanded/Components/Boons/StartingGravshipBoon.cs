using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VanillaGravshipExpanded;
using Verse;

namespace Rokk.Playwright.Compat.VanillaGravshipExpanded.Components.Boons
{
    /// <summary>
    /// Changes which class of ships the player can choose from, and how much fuel and oxygen the ship starts with.
    /// </summary>
    public class StartingGravshipBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_VGE_StartingGravship";
        public override bool HasHelp => true;

        public string ShipClass = GravshipPartUtils.DefaultShipClass;
        public int Astrofuel = GravshipPartUtils.DefaultAstrofuel;
        private string AstrofuelBuffer = GravshipPartUtils.DefaultAstrofuel.ToString();
        public int Oxygen = GravshipPartUtils.DefaultOxygen;
        private string OxygenBuffer = GravshipPartUtils.DefaultOxygen.ToString();

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            return playwright.Origin?.EffectiveArrivalMethod == PlayerPawnsArriveMethod.Gravship;
        }

        /// <summary>
        /// Creates a boon with the settings of the scenario's own part, or null if the scenario doesn't have one.
        /// </summary>
        public static StartingGravshipBoon FromScenario(Scenario scenario)
        {
            ScenPart_ChooseStartingGravship part = GravshipPartUtils.FindPart(scenario.AllParts);
            if (part == null)
            {
                return null;
            }
            var boon = new StartingGravshipBoon();
            boon.CopySettingsFrom(part);
            return boon;
        }

        private void CopySettingsFrom(ScenPart_ChooseStartingGravship part)
        {
            ShipClass = part.tag;
            Astrofuel = Mathf.RoundToInt(part.startingAstrofuel);
            AstrofuelBuffer = Astrofuel.ToString();
            Oxygen = Mathf.RoundToInt(part.startingOxygen);
            OxygenBuffer = Oxygen.ToString();
        }

        private static string GetShipClassLabel(string shipClass)
        {
            // Other mods can add their own classes, which won't have a translation
            string key = "Playwright.Components.Boons.Compat_VGE_StartingGravship.ShipClass." + shipClass;
            return key.CanTranslate() ? key.Translate().ToString() : shipClass;
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            boonContentListing.Gap();
            if (boonContentListing.ButtonTextLabeled("Playwright.Components.Boons.Compat_VGE_StartingGravship.ShipClass".Translate(), GetShipClassLabel(ShipClass)))
            {
                var options = new List<FloatMenuOption>();
                foreach (string shipClass in GravshipPartUtils.GetShipClasses())
                {
                    options.Add(new FloatMenuOption(GetShipClassLabel(shipClass), () =>
                    {
                        ShipClass = shipClass;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            string ships = GravshipPartUtils.GetShips(ShipClass)
                .Select(shipDef => shipDef.LabelCap.ToString())
                .ToCommaList();
            boonContentListing.Label("Playwright.Components.Boons.Compat_VGE_StartingGravship.Ships".Translate(ships));
            boonContentListing.Gap();

            DoAmountContents(boonContentListing, "Playwright.Components.Boons.Compat_VGE_StartingGravship.Astrofuel", ref Astrofuel, ref AstrofuelBuffer);
            DoAmountContents(boonContentListing, "Playwright.Components.Boons.Compat_VGE_StartingGravship.Oxygen", ref Oxygen, ref OxygenBuffer);
        }

        private static void DoAmountContents(Listing_AutoFitVertical boonContentListing, string translationKey, ref int amount, ref string buffer)
        {
            // Label on the left, number entry on the right
            Rect rect = boonContentListing.GetRect(24f);
            TooltipHandler.TipRegion(rect, (translationKey + ".Help").Translate());
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect.LeftHalf(), translationKey.Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.IntEntry(rect.RightHalf(), ref amount, ref buffer, 5);
            if (amount < 0)
            {
                amount = 0;
                buffer = "0";
            }
            boonContentListing.Gap();
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // Without a gravship arrival, the player would get to choose a ship that never appears
            if (ScenPartUtils.GetArrivalMethod(scenarioParts) != PlayerPawnsArriveMethod.Gravship)
            {
                return;
            }
            scenarioParts.RemoveAll(part => part is ScenPart_ChooseStartingGravship);
            scenarioParts.Add(GravshipPartUtils.MakePart(ShipClass, Astrofuel, Oxygen));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart_ChooseStartingGravship part = context.RemainingOfDef<ScenPart_ChooseStartingGravship>(DefOfs.ScenPartDefOf.VGE_ChooseStartingGravship).FirstOrDefault();
            if (part == null)
            {
                return false;
            }
            CopySettingsFrom(part);
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ShipClass, nameof(ShipClass), GravshipPartUtils.DefaultShipClass);
            Scribe_Values.Look(ref Astrofuel, nameof(Astrofuel), GravshipPartUtils.DefaultAstrofuel);
            Scribe_Values.Look(ref Oxygen, nameof(Oxygen), GravshipPartUtils.DefaultOxygen);
            AstrofuelBuffer = Astrofuel.ToString();
            OxygenBuffer = Oxygen.ToString();
        }
    }
}
