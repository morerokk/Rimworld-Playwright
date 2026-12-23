using Cities;
using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.Compat.RimCities.Components.SpecialConditions
{
    /// <summary>
    /// Makes the starting site a city. RimCities has separate scenario parts for cities and citadels, this combines them.
    /// </summary>
    public class StartInCitySpecialCondition : SpecialConditionComponent
    {
        public const string Citadel = "Citadel";

        // The kind of city is a private enum
        private static readonly FieldInfo InhabitantKindField = AccessTools.Field(typeof(ScenPart_StartCity), "inhabitantKind");

        public override string Id => "SpecialConditions.Compat_RimCities_StartInCity";
        public override bool HasHelp => true;

        /// <summary>
        /// The name of one of RimCities' inhabitant kinds, or <see cref="Citadel"/>.
        /// </summary>
        public string CityType = "Abandoned";

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            // The city replaces the starting site, which conflicts with scenarios that bring their own map (such as starting in orbit)
            return !HasForcedMap(playwright.Origin?.BasedOnScenario?.scenario?.AllParts) && !HasForcedMap(playwright.CustomScenParts);
        }

        private static bool HasForcedMap(IEnumerable<ScenPart> parts)
        {
            return parts?.Any(part => part is ScenPart_ForcedMap) == true;
        }

        private static IEnumerable<string> GetCityTypes()
        {
            return Enum.GetNames(InhabitantKindField.FieldType).Concat(new[] { Citadel });
        }

        private static string GetCityTypeLabel(string cityType)
        {
            if (cityType == Citadel)
            {
                return "Playwright.Components.SpecialConditions.Compat_RimCities_StartInCity.Citadel".Translate();
            }
            // This is RimCities' own translation
            return (cityType + "CityKind").Translate();
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            specialConditionContentListing.Gap();
            if (specialConditionContentListing.ButtonTextLabeled("Playwright.Components.SpecialConditions.Compat_RimCities_StartInCity.CityType".Translate(), GetCityTypeLabel(CityType)))
            {
                var options = new List<FloatMenuOption>();
                foreach (string cityType in GetCityTypes())
                {
                    options.Add(new FloatMenuOption(GetCityTypeLabel(cityType), () =>
                    {
                        CityType = cityType;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            string descriptionKey = "Playwright.Components.SpecialConditions.Compat_RimCities_StartInCity.CityType." + CityType;
            if (descriptionKey.CanTranslate())
            {
                specialConditionContentListing.Label(descriptionKey.Translate());
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            if (HasForcedMap(scenarioParts))
            {
                return;
            }

            if (CityType == Citadel)
            {
                scenarioParts.Add(ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartCitadel));
                return;
            }

            ScenPart part = ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.StartCity);
            InhabitantKindField.SetValue(part, Enum.Parse(InhabitantKindField.FieldType, CityType));
            scenarioParts.Add(part);
        }

        /// <summary>
        /// RimCities throws an error while generating a citadel if the world has no permanently hostile faction that can live there.
        /// </summary>
        public bool IsMissingCitadelFaction(PlaywrightStructure playwright)
        {
            return CityType == Citadel
                && !playwright.EnemyFactions.Any(faction => faction.Id == AllOtherFactions.ComponentId)
                // Same requirements as RimCities
                && !playwright.AllFactions.Any(faction => faction.FactionDef != null
                    && !faction.FactionDef.hidden
                    && !faction.FactionDef.CanEverBeNonHostile
                    && !faction.FactionDef.techLevel.IsNeolithicOrWorse());
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart_StartCity cityPart = context.RemainingOfDef<ScenPart_StartCity>(DefOfs.ScenPartDefOf.StartCity).FirstOrDefault();
            CityType = cityPart != null ? InhabitantKindField.GetValue(cityPart).ToString() : Citadel;
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref CityType, nameof(CityType), "Abandoned");
            if (Scribe.mode == LoadSaveMode.LoadingVars && !GetCityTypes().Contains(CityType))
            {
                CityType = "Abandoned";
            }
        }
    }
}
