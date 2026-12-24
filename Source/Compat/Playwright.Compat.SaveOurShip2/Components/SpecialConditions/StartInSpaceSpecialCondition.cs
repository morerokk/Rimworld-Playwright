using RimWorld;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using SaveOurShip2;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.SaveOurShip2.Components.SpecialConditions
{
    /// <summary>
    /// Start the game on a space ship, or on a location like a space station or moon base.
    /// </summary>
    public class StartInSpaceSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_SoS2_StartInSpace";
        public override bool HasHelp => true;
        public override bool ReplacesStartingMap => true;

        /// <summary>
        /// Either <see cref="ShipStartFlags.Ship"/> or <see cref="ShipStartFlags.Station"/>.
        /// </summary>
        public ShipStartFlags StartType = ShipStartFlags.Ship;
        /// <summary>
        /// The ship or station to start on, null for a random one.
        /// </summary>
        public ShipDef Ship;
        /// <summary>
        /// Only applies to ships, stations are never damaged any further.
        /// </summary>
        public bool Damaged = true;

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            return !playwright.ReplacesStartingMap && playwright.Origin?.EffectiveArrivalMethod != PlayerPawnsArriveMethod.Gravship;
        }

        private static string GetStartTypeLabel(ShipStartFlags startType)
        {
            return ("Playwright.Components.SpecialConditions.Compat_SoS2_StartInSpace.StartType." + startType).Translate();
        }

        private static string GetShipLabel(ShipDef ship)
        {
            return (ship ?? StartInSpaceUtils.RandomShip).LabelCap;
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            specialConditionContentListing.Gap();
            if (specialConditionContentListing.ButtonTextLabeled("Playwright.Components.SpecialConditions.Compat_SoS2_StartInSpace.StartType".Translate(), GetStartTypeLabel(StartType)))
            {
                var options = new List<FloatMenuOption>();
                foreach (ShipStartFlags startType in new[] { ShipStartFlags.Ship, ShipStartFlags.Station })
                {
                    options.Add(new FloatMenuOption(GetStartTypeLabel(startType), () =>
                    {
                        if (StartType != startType)
                        {
                            StartType = startType;
                            Ship = null;
                        }
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            if (specialConditionContentListing.ButtonTextLabeled("Playwright.Components.SpecialConditions.Compat_SoS2_StartInSpace.Ship".Translate(), GetShipLabel(Ship)))
            {
                List<ShipDef> ships = StartInSpaceUtils.GetShips(StartType);
                var options = new List<FloatMenuOption>()
                {
                    new FloatMenuOption(GetShipLabel(null), () => Ship = null)
                };
                foreach (ShipDef ship in ships)
                {
                    // Once every ship is unlocked in SoS2, some of them have the same name
                    string label = GetShipLabel(ship);
                    if (ships.Any(otherShip => otherShip != ship && otherShip.label == ship.label))
                    {
                        label += $" ({ship.defName})";
                    }
                    options.Add(new FloatMenuOption(label, () => Ship = ship));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            if (StartType == ShipStartFlags.Ship)
            {
                specialConditionContentListing.CheckboxLabeled("Playwright.Components.SpecialConditions.Compat_SoS2_StartInSpace.Damaged".Translate(), ref Damaged, "Playwright.Components.SpecialConditions.Compat_SoS2_StartInSpace.Damaged.Help".Translate());
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(StartInSpaceUtils.MakePart(StartType, Ship, StartType == ShipStartFlags.Ship && Damaged));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart part = StartInSpaceUtils.FindPart(context.RemainingParts);
            if (part == null)
            {
                return false;
            }

            StartType = StartInSpaceUtils.GetStartType(part);
            if (StartType != ShipStartFlags.Ship && StartType != ShipStartFlags.Station)
            {
                return false;
            }
            Ship = StartInSpaceUtils.GetShip(part);
            Damaged = StartInSpaceUtils.GetDamaged(part);
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref StartType, nameof(StartType), ShipStartFlags.Ship);
            Scribe_Defs.Look(ref Ship, nameof(Ship));
            Scribe_Values.Look(ref Damaged, nameof(Damaged), true);
        }
    }
}
