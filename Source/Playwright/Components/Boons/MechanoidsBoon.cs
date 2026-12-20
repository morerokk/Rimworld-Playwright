using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class MechanoidsBoon : BoonComponent
    {
        public override string Id => "Boons.Mechanoids";
        public override bool IsAvailable => ModsConfig.BiotechActive;

        public List<PawnKindDef> MechKinds = new List<PawnKindDef>()
        {
            DefOfs.PawnKindDefOf.Mech_Lifter,
            DefOfs.PawnKindDefOf.Mech_Constructoid
        };
        public bool StartWithResearch = true;

        private IEnumerable<PawnKindDef> GetAllowedMechs()
        {
            return DefDatabase<PawnKindDef>.AllDefs
                .Where(def => def.RaceProps.IsMechanoid)
                .Where(def => def.race.GetCompProperties<CompProperties_OverseerSubject>() != null);
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            boonContentListing.CheckboxLabeled("Playwright.Components.Boons.Mechanoids.StartWithResearch".Translate(), ref StartWithResearch, "Playwright.Components.Boons.Mechanoids.StartWithResearch.Help".Translate());

            if (boonContentListing.ButtonText("Playwright.Components.Boons.Mechanoids.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (var mechKindDef in GetAllowedMechs())
                {
                    options.Add(new FloatMenuOption(mechKindDef.LabelCap, () =>
                    {
                        MechKinds.Add(mechKindDef);
                    }, mechKindDef.race.uiIcon, mechKindDef.race.uiIconColor));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(boonContentListing, MechKinds, kindDef => kindDef.LabelCap, kindDef => kindDef.race.uiIcon, kindDef => kindDef.race.uiIconColor, kindDef => MechKinds.Remove(kindDef));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs kindsConfigurePart = null;

            ScenPart_ConfigPage_ConfigureStartingPawns regularConfigurePart = scenarioParts
                .Where(part => part.def == ScenPartDefOf.ConfigPage_ConfigureStartingPawns)
                .Cast<ScenPart_ConfigPage_ConfigureStartingPawns>()
                .FirstOrDefault();

            // We need either a regular configpage part, or a kinddef part.
            // Other types are not supported and will throw an error.
            if (regularConfigurePart != null)
            {
                kindsConfigurePart = ScenPartUtils.ConvertConfigureStartingPawnsToKindDefs(regularConfigurePart, ScenPartUtils.GetBasicStartingPawnKind(scenario));
                scenarioParts.Remove(regularConfigurePart);
                scenarioParts.Add(kindsConfigurePart);
            }
            else
            {
                kindsConfigurePart = scenarioParts
                    .Where(part => part.def == Playwright.DefOfs.ScenPartDefOf.ConfigurePawnsKindDefs)
                    .Cast<ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs>()
                    .FirstOrDefault();
            }

            if (kindsConfigurePart == null)
            {
                throw new PlaywrightBuilderException("Playwright.Components.Boons.Mechanoids.ErrorUnsupportedConfigPage".Translate());
            }

            // Add mechanitor pawnkind if it doesn't exist yet.
            var mechanitorPawnKindCount = kindsConfigurePart.kindCounts
                .FirstOrDefault(kind => kind.kindDef == DefOfs.PawnKindDefOf.Mechanitor); // The Mechanitor scenario uses Mechanitor, NOT the Mechanitor_Basic that's been built into the default defofs
            // Only if a mechanitor had to be added, a regular pawn makes way for them. If the scenario already starts with one, nothing changes.
            bool addedMechanitor = false;
            if (mechanitorPawnKindCount != null)
            {
                if (mechanitorPawnKindCount.count == 0)
                {
                    mechanitorPawnKindCount.count = 1;
                    mechanitorPawnKindCount.countBuffer = "1";
                    addedMechanitor = true;
                }
            }
            else
            {
                addedMechanitor = true;
                kindsConfigurePart.kindCounts.Add(new PawnKindCount()
                {
                    count = 1,
                    countBuffer = "1",
                    kindDef = DefOfs.PawnKindDefOf.Mechanitor,
                    requiredAtStart = true
                });
            }

            // If possible, deduct 1 regular colonist (the player faction's basic pawn kind, e.g. a tribesperson for tribals) from the preparation screen.
            // Not an error if none such exist, the player will just start with an extra colonist (big whoop).
            PawnKindDef basicPawnKind = ScenPartUtils.GetBasicStartingPawnKind(scenario);
            var colonistPawnKindCount = kindsConfigurePart.kindCounts
                .FirstOrDefault(kind => kind.kindDef == basicPawnKind)
                ?? kindsConfigurePart.kindCounts.FirstOrDefault(kind => kind.kindDef == PawnKindDefOf.Colonist);
            if (addedMechanitor && colonistPawnKindCount != null && colonistPawnKindCount.count > 0)
            {
                colonistPawnKindCount.count -= 1;
                colonistPawnKindCount.countBuffer = colonistPawnKindCount.count.ToString();
            }

            // Add Mechs
            foreach (var mechKind in MechKinds)
            {
                scenarioParts.Add(ScenPartUtils.MakeStartingMechPart(mechKind, 1f));
            }

            // Add starting research for microelectronics, batteries and basic mechtech if the scenario doesn't explicitly have it already.
            if (StartWithResearch)
            {
                var existingResearchParts = scenarioParts
                    .Where(part => part.def == DefOfs.ScenPartDefOf.StartingResearch)
                    .Cast<ScenPart_StartingResearch>()
                    .ToList();
                // Thanks private access modifiers
                bool microelectronicsFound = false;
                bool batteriesFound = false;
                bool basicMechtechFound = false;
                FieldInfo projectInfo = AccessTools.Field(typeof(ScenPart_StartingResearch), "project");
                foreach (ScenPart_StartingResearch researchPart in existingResearchParts)
                {
                    ResearchProjectDef researchProject = (ResearchProjectDef)projectInfo.GetValue(researchPart);
                    if (researchProject == ResearchProjectDefOf.MicroelectronicsBasics)
                    {
                        microelectronicsFound = true;
                    }
                    if (researchProject == ResearchProjectDefOf.Batteries)
                    {
                        batteriesFound = true;
                    }
                    if (researchProject == ResearchProjectDefOf.BasicMechtech)
                    {
                        basicMechtechFound = true;
                    }
                }

                if (!microelectronicsFound)
                {
                    scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(ResearchProjectDefOf.MicroelectronicsBasics));
                }
                if (!batteriesFound)
                {
                    scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(ResearchProjectDefOf.Batteries));
                }
                if (!basicMechtechFound)
                {
                    scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(ResearchProjectDefOf.BasicMechtech));
                }
            }
        }

        // Claims starting research too, before the starting research boon can
        public override int ImportPriority => 100;

        public override bool TryImport(ScenarioImportContext context)
        {
            // Only works if the origin already starts with a mechanitor: otherwise this boon would change the starting pawns,
            // and the scenario's pawns would have to be "un-changed" first, which can't be done reliably.
            FieldInfo mechKindInfo = AccessTools.Field(typeof(ScenPart_StartingMech), "mechKind");
            List<ScenPart_StartingMech> mechParts = context.RemainingOfDef<ScenPart_StartingMech>(DefOfs.ScenPartDefOf.StartingMech);
            if (mechParts.Count == 0)
            {
                return false;
            }

            StartWithResearch = true;
            if (context.TryClaimEntries(this, MechKinds, mechParts, part => mechKindInfo.GetValue(part) as PawnKindDef))
            {
                return true;
            }
            StartWithResearch = false;
            return context.TryClaimEntries(this, MechKinds, mechParts, part => mechKindInfo.GetValue(part) as PawnKindDef);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref MechKinds, nameof(MechKinds), LookMode.Def);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Defs from mods that are no longer loaded come back as null
                MechKinds = MechKinds ?? new List<PawnKindDef>();
                MechKinds.RemoveAll(def => def == null);
            }
            Scribe_Values.Look(ref StartWithResearch, nameof(StartWithResearch), true);
        }
    }
}
