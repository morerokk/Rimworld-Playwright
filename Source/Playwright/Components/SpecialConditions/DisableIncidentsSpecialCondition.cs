using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class DisableIncidentsSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.DisableIncidents";

        public List<IncidentDef> DisabledIncidents = new List<IncidentDef>();

        private IEnumerable<IncidentDef> GetAllowedIncidents()
        {
            return DefDatabase<IncidentDef>.AllDefs
                // Some defs can already be disabled through other win/special conditions specifically, don't need them here.
                // Journey offer can still be disabled specifically, for if the player wants to disable the journey offer but build the ship themselves.
                .Where(def =>
                    def != DefOfs.IncidentDefOf.StrangerInBlackJoin
                    && def != DefOfs.IncidentDefOf.GiveQuest_EndGame_ArchonexusVictory
                    && def != DefOfs.IncidentDefOf.GiveQuest_EndGame_RoyalAscent
                    && def != DefOfs.IncidentDefOf.GiveQuest_MechanoidSignal)
                .Where(def => !DisabledIncidents.Contains(def));
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.DisableIncidents.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();

                foreach (IncidentDef incidentDef in GetAllowedIncidents())
                {
                    options.Add(new FloatMenuOption(incidentDef.LabelCap, () =>
                    {
                        DisabledIncidents.Add(incidentDef);
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(specialConditionContentListing, DisabledIncidents, incidentDef => incidentDef.LabelCap, incidentDef => DisabledIncidents.Remove(incidentDef));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (var incidentDef in DisabledIncidents)
            {
                if (incidentDef == null)
                {
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakeDisableIncidentPart(incidentDef));
            }
        }

        // Goes last, so that more specific components (like "disable stranger in black") get their incidents first
        public override int ImportPriority => -100;

        public override bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaimEntries(this, DisabledIncidents, context.RemainingOfDef<ScenPart_IncidentBase>(DefOfs.ScenPartDefOf.DisableIncident),
                part => ScenarioImporter.GetIncident(part));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref DisabledIncidents, nameof(DisabledIncidents), LookMode.Def);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Defs from mods that are no longer loaded come back as null
                DisabledIncidents = DisabledIncidents ?? new List<IncidentDef>();
                DisabledIncidents.RemoveAll(def => def == null);
            }
        }
    }
}
