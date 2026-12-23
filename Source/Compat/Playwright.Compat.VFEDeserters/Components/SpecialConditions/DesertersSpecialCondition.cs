using RimWorld;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using VFED;

namespace Rokk.Playwright.Compat.VFEDeserters.Components.SpecialConditions
{
    /// <summary>
    /// Start the game as a member of the Deserters, with a certain amount of visibility to the Empire.
    /// </summary>
    public class DesertersSpecialCondition : SpecialConditionComponent
    {
        public const string ComponentId = "SpecialConditions.Compat_VFED_Deserters";
        private const int MaxVisibility = 100;

        public override string Id => ComponentId;
        public override bool HasHelp => true;

        public int Visibility = 0;

        public override bool IsAvailableFor(PlaywrightStructure playwright)
        {
            return !IsEmpireAllied(playwright);
        }

        /// <summary>
        /// Deserting makes the Empire hostile, so they can't be an ally at the same time.
        /// </summary>
        public static bool IsEmpireAllied(PlaywrightStructure playwright)
        {
            return playwright.AllyFactions.Any(faction => faction.FactionDef == FactionDefOf.Empire);
        }

        /// <summary>
        /// Whether the Empire is left out of the world, because neither they nor the "all others" of their group were chosen.
        /// </summary>
        public static bool IsEmpireRemoved(PlaywrightStructure playwright)
        {
            if (playwright.IsFactionSelectedAnywhere(FactionDefOf.Empire))
            {
                return false;
            }
            return (FactionUtils.GetDefaultNeutralFactions().Contains(FactionDefOf.Empire) && !playwright.NeutralFactions.Any(faction => faction.Id == AllOtherFactions.ComponentId))
                || (FactionUtils.GetDefaultEnemyFactions().Contains(FactionDefOf.Empire) && !playwright.EnemyFactions.Any(faction => faction.Id == AllOtherFactions.ComponentId));
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            specialConditionContentListing.Gap();
            Visibility = Mathf.RoundToInt(specialConditionContentListing.SliderLabeled(
                "Playwright.Components.SpecialConditions.Compat_VFED_Deserters.Visibility".Translate(Visibility),
                Visibility, 0f, MaxVisibility,
                tooltip: "Playwright.Components.SpecialConditions.Compat_VFED_Deserters.Visibility.Help".Translate()));

            VisibilityLevelDef level = DefDatabase<VisibilityLevelDef>.AllDefs
                .FirstOrDefault(levelDef => levelDef.visibilityRange.min <= Visibility && levelDef.visibilityRange.max >= Visibility);
            if (level != null)
            {
                specialConditionContentListing.Label("Playwright.Components.SpecialConditions.Compat_VFED_Deserters.VisibilityLevel".Translate(level.LabelCap), tooltip: level.description);
            }

            if (Visibility >= MaxVisibility)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = Color.yellow;
                specialConditionContentListing.Label("Playwright.Components.SpecialConditions.Compat_VFED_Deserters.DivineInfernoWarning".Translate());
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            var part = (ScenPart_StartDeserting)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.VFED_StartDeserting);
            part.startingVisibility = Visibility;
            scenarioParts.Add(part);
        }

        /// <summary>
        /// Creates a special condition with the settings of the scenario's own part, or the default settings if it doesn't have one.
        /// </summary>
        public static DesertersSpecialCondition FromScenario(Scenario scenario)
        {
            ScenPart_StartDeserting part = scenario.AllParts.OfType<ScenPart_StartDeserting>().FirstOrDefault();
            return new DesertersSpecialCondition()
            {
                Visibility = part?.startingVisibility ?? 0
            };
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart_StartDeserting part = context.RemainingOfDef<ScenPart_StartDeserting>(DefOfs.ScenPartDefOf.VFED_StartDeserting).FirstOrDefault();
            if (part == null)
            {
                return false;
            }
            Visibility = part.startingVisibility;
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Visibility, nameof(Visibility), 0);
        }
    }
}
