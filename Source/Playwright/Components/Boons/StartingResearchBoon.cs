using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class StartingResearchBoon : BoonComponent
    {
        public override string Id => "Boons.StartingResearch";

        public List<ResearchProjectDef> ResearchProjects = new List<ResearchProjectDef>();

        private IEnumerable<ResearchProjectDef> PossibleResearchProjects(OriginComponent origin)
        {
            // The origin's player faction determines the research projects the player starts with,
            // don't show any projects that would already be researched anyway
            FactionDef playerFactionDef;
            if (origin is CustomOrigin) // Custom origin was maybe a mistake, but if this is the only "weird" one it's fine
            {
                var customOrigin = origin as CustomOrigin;
                playerFactionDef = customOrigin.Faction;
            }
            else if (origin.PlayerFaction != null)
            {
                playerFactionDef = origin.PlayerFaction;
            }
            else if (origin.BasedOnScenario != null)
            {
                FieldInfo playerFactionInfo = AccessTools.Field(typeof(Scenario), "playerFaction");
                ScenPart_PlayerFaction playerFactionPart = (ScenPart_PlayerFaction)playerFactionInfo.GetValue(origin.BasedOnScenario.scenario);

                FieldInfo factionDefInfo = AccessTools.Field(typeof(ScenPart_PlayerFaction), "factionDef");
                playerFactionDef = (FactionDef)factionDefInfo.GetValue(playerFactionPart);
            }
            else
            {
                // Well, what can you do, really?
                Log.WarningOnce("[Playwright] Starting research boon: unable to find player faction in origin, falling back on PlayerTribe", 595003);
                playerFactionDef = FactionDefOf.PlayerTribe;
            }

            var result = DefDatabase<ResearchProjectDef>.AllDefs;
            if (playerFactionDef.startingResearchTags == null)
            {
                return result;
            }

            return result.Where(def =>
            {
                if (def.tags == null)
                {
                    return true;
                }
                return !def.tags.Any(tag => playerFactionDef.startingResearchTags.Contains(tag));
            });
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.StartingResearch.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (var researchProjectDef in PossibleResearchProjects(origin))
                {
                    options.Add(new FloatMenuOption(researchProjectDef.LabelCap, () =>
                    {
                        ResearchProjects.Add(researchProjectDef);
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(boonContentListing, ResearchProjects, researchProjectDef => researchProjectDef.LabelCap, researchProjectDef => ResearchProjects.Remove(researchProjectDef));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (var researchProject in ResearchProjects)
            {
                if (researchProject == null)
                {
                    Log.WarningOnce("[Playwright] Starting research boon: research project def was null, skipping", 595004);
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(researchProject));
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            FieldInfo projectInfo = AccessTools.Field(typeof(ScenPart_StartingResearch), "project");
            return context.TryClaimEntries(this, ResearchProjects, context.RemainingOfDef<ScenPart_StartingResearch>(DefOfs.ScenPartDefOf.StartingResearch),
                part => projectInfo.GetValue(part) as ResearchProjectDef);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref ResearchProjects, nameof(ResearchProjects), LookMode.Def);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Defs from mods that are no longer loaded come back as null
                ResearchProjects = ResearchProjects ?? new List<ResearchProjectDef>();
                ResearchProjects.RemoveAll(def => def == null);
            }
        }
    }
}
