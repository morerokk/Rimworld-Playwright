using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Vehicles;
using Verse;

namespace Rokk.Playwright.Compat.VehicleFramework.Components.Boons
{
    public class VehiclesBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_VehicleFramework_Vehicles";

        public List<VehicleDef> Vehicles = new List<VehicleDef>();

        private IEnumerable<VehicleDef> GetAllowedVehicles()
        {
            return DefDatabase<VehicleDef>.AllDefs;
        }

        private string GetVehicleLabel(VehicleDef vehicleDef)
        {
            if (vehicleDef == null)
            {
                return "VF_RandomVehicle".Translate();
            }
            return vehicleDef.LabelCap;
        }

        private Texture2D GetVehicleIcon(VehicleDef vehicleDef)
        {
            if (vehicleDef == null)
            {
                return null;
            }
            return vehicleDef.uiIcon;
        }

        private Color GetVehicleIconColor(VehicleDef vehicleDef)
        {
            if (vehicleDef == null)
            {
                return Color.white;
            }
            return vehicleDef.uiIconColor;
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.Compat_VehicleFramework_Vehicles.Add".Translate()))
            {
                var options = new List<FloatMenuOption>()
                {
                    new FloatMenuOption("VF_RandomVehicle".Translate(), () =>
                    {
                        Vehicles.Add(null);
                    })
                };

                foreach (VehicleDef vehicleDef in GetAllowedVehicles())
                {
                    options.Add(new FloatMenuOption(vehicleDef.LabelCap, () =>
                    {
                        Vehicles.Add(vehicleDef);
                    }, vehicleDef.uiIcon, vehicleDef.uiIconColor));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(boonContentListing, Vehicles, vehicleDef => GetVehicleLabel(vehicleDef), vehicleDef => GetVehicleIcon(vehicleDef), vehicleDef => GetVehicleIconColor(vehicleDef), vehicleDef => Vehicles.Remove(vehicleDef));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            FieldInfo vehicleDefInfo = AccessTools.Field(typeof(ScenPart_StartingVehicle), "vehicleDef");
            foreach (VehicleDef vehicleDef in Vehicles)
            {
                ScenPart_StartingVehicle part = (ScenPart_StartingVehicle)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartingVehicle);
                vehicleDefInfo.SetValue(part, vehicleDef);
                scenarioParts.Add(part);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Vehicles, nameof(Vehicles), LookMode.Def);
        }
    }
}
