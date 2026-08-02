using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class NovicesBoon : BoonComponent
    {
        public override string Id => "Boons.Novices";
        public override bool IsAvailable => ModsConfig.RoyaltyActive;

        public FactionDef Faction = FactionDefOf.Empire;
        public RoyalTitleDef RoyalTitle = DefOfs.RoyalTitleDefOf.Yeoman;
        public bool ApplyPsylinks = true;

        private string FactionLabel => Faction != null ? Faction.LabelCap.ToString() : "Playwright.Components.Boons.Novices.Faction.SelectFaction".Translate().ToString();
        private string RoyalTitleLabel => RoyalTitle != null ? RoyalTitle.LabelCap.ToString() : "Playwright.Components.Boons.Novices.RoyalTitle.SelectTitle".Translate().ToString();

        private IEnumerable<FactionDef> GetAllowedFactions()
        {
            return DefDatabase<FactionDef>.AllDefs
                .Where(def => !def.isPlayer && !def.hidden && def.HasRoyalTitles)
                .Where(def => def.defName != "MF_Corporation"); // Already handled by Mort's Factions: The Corporation integration
        }

        private List<RoyalTitleDef> GetAllowedRoyalTitles()
        {
            if (Faction == null)
            {
                return new List<RoyalTitleDef>();
            }

            return Faction.RoyalTitlesAwardableInSeniorityOrderForReading;
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            // Faction selector
            var allowedFactions = GetAllowedFactions().ToList();
            if (allowedFactions.Count > 1)
            {
                boonContentListing.Label("Playwright.Components.Boons.Novices.Faction".Translate());
                if (boonContentListing.ButtonText(FactionLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var factionDef in allowedFactions)
                    {
                        options.Add(new FloatMenuOption(factionDef.LabelCap, () =>
                        {
                            Faction = factionDef;
                            RoyalTitle = GetAllowedRoyalTitles().FirstOrDefault();
                        }, factionDef.FactionIcon, factionDef.DefaultColor));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
            }
            else if (allowedFactions.Count == 1)
            {
                Faction = allowedFactions.First();
            }
            else
            {
                boonContentListing.Label("Playwright.Components.Boons.Novices.Faction.ErrorNoFactions".Translate());
                return;
            }

            // Title selector
            boonContentListing.Label("Playwright.Components.Boons.Novices.RoyalTitle".Translate());
            if (boonContentListing.ButtonText(RoyalTitleLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (var royalTitleDef in GetAllowedRoyalTitles())
                {
                    options.Add(new FloatMenuOption(royalTitleDef.LabelCap, () => RoyalTitle = royalTitleDef));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            // Psylink yes/no selector
            boonContentListing.CheckboxLabeled("Playwright.Components.Boons.Novices.ApplyPsylinks".Translate(), ref ApplyPsylinks, "Playwright.Components.Boons.Novices.ApplyPsylinks.Help".Translate());
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            if (Faction == null || RoyalTitle == null)
            {
                return;
            }

            // Royal Title
            // Due to my own laziness, we're reusing the start with honor part which should work fine.
            // We tally up the required honor to get up to said title, and then just apply that amount of honor.
            var titles = GetAllowedRoyalTitles();
            if (titles.Count == 0)
            {
                throw new PlaywrightBuilderException("Playwright.Components.Boons.Novices.ErrorNoTitles".Translate());
            }
            int requiredHonor = 0;
            foreach (var title in titles)
            {
                requiredHonor += title.favorCost;
                if (title == RoyalTitle)
                {
                    break;
                }
            }
            scenarioParts.Add(ScenPartUtils.MakeStartWithHonorPart(Faction, requiredHonor, 1f, PawnGenerationContext.PlayerStarter, true));

            // Psylink
            if (ApplyPsylinks && RoyalTitle.maxPsylinkLevel > 0)
            {
                scenarioParts.Add(ScenPartUtils.MakeForcedPsylinkLevelPart(new FloatRange(RoyalTitle.maxPsylinkLevel, RoyalTitle.maxPsylinkLevel), 1f, PawnGenerationContext.PlayerStarter));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref RoyalTitle, nameof(RoyalTitle));
            Scribe_Defs.Look(ref Faction, nameof(Faction));
            Scribe_Values.Look(ref ApplyPsylinks, nameof(ApplyPsylinks), true);
        }
    }
}
