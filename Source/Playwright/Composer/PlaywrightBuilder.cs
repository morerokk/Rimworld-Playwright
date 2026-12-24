using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Verse;

namespace Rokk.Playwright.Composer
{
    /// <summary>
    /// Compiles a PlaywrightStructure into a scenario.
    /// </summary>
    public class PlaywrightBuilder
    {
        /// <summary>
        /// Compile a playwright into a scenario.
        /// </summary>
        /// <param name="dryRun">If true, this scenario is intended to only be used for preview or validation purposes, and is not a real scenario that is about to be saved to disk.</param>
        /// <returns></returns>
        public virtual Scenario MakeScenario(PlaywrightStructure playwright, bool dryRun = false)
        {
            Scenario scenario = this.MakeScenarioWithoutCustomScenParts(playwright, dryRun);

            FieldInfo partsInfo = AccessTools.Field(typeof(Scenario), "parts");
            List<ScenPart> parts = partsInfo.GetValue(scenario) as List<ScenPart>;

            this.ProcessCustomScenParts(playwright, scenario, parts);

            return scenario;
        }

        /// <summary>
        /// Compile a playwright into a scenario, minus the chosen custom scenparts.
        /// </summary>
        /// <param name="dryRun">If true, this scenario is intended to only be used for preview or validation purposes, and is not a real scenario that is about to be saved to disk.</param>
        public virtual Scenario MakeScenarioWithoutCustomScenParts(PlaywrightStructure playwright, bool dryRun = false)
        {
            if (playwright == null)
            {
                throw new ArgumentNullException(nameof(playwright), "playwright cannot be null");
            }

            if (playwright.Origin == null)
            {
                throw new PlaywrightBuilderException("Playwright Origin was null, did you select an Origin/Scenario?", playwright);
            }

            Scenario scenario = this.GenerateDefaultScenario(playwright);

            FieldInfo partsInfo = AccessTools.Field(typeof(Scenario), "parts");
            List<ScenPart> parts = partsInfo.GetValue(scenario) as List<ScenPart>;

            HookRegistration.CallScenarioPreMutated(playwright, scenario, parts, dryRun);

            // Origin
            playwright.Origin.MutateScenarioWithExtensions(scenario, parts);

            // Boons
            this.ProcessBoons(playwright, scenario, parts);

            // Factions
            HookRegistration.CallScenarioPreFaction(playwright, scenario, parts, dryRun);
            this.ProcessFactions(playwright, scenario, parts);
            HookRegistration.CallScenarioPostFaction(playwright, scenario, parts, dryRun);

            // Win conditions
            HookRegistration.CallScenarioPreWinCondition(playwright, scenario, parts, dryRun);
            this.ProcessWinConditions(playwright, scenario, parts);
            HookRegistration.CallScenarioPostWinCondition(playwright, scenario, parts, dryRun);

            // Special conditions
            this.ProcessSpecialConditions(playwright, scenario, parts);

            HookRegistration.CallScenarioPostMutated(playwright, scenario, parts, dryRun);

            return scenario;
        }

        /// <summary>
        /// Generate the scenario that an origin makes by itself, without any other components or custom parts.
        /// Used by the scenario importer to find out which parts belong to an origin.
        /// </summary>
        /// <remarks>
        /// The "pre-mutated" hooks are run (as a dry run), just like in <see cref="MakeScenarioWithoutCustomScenParts"/>,
        /// because they can change the origin's base scenario (for example, addons stripping parts that a component of theirs adds instead).
        /// </remarks>
        public virtual Scenario MakeOriginScenario(OriginComponent origin)
        {
            if (origin == null)
            {
                throw new ArgumentNullException(nameof(origin));
            }

            // Placeholder texts, so that no random scenario name has to be generated
            var structure = new PlaywrightStructure()
            {
                Origin = origin,
                Name = "-",
                DescriptionShort = "-",
                Description = "-"
            };
            Scenario scenario = this.GenerateDefaultScenario(structure);

            FieldInfo partsInfo = AccessTools.Field(typeof(Scenario), "parts");
            List<ScenPart> parts = partsInfo.GetValue(scenario) as List<ScenPart>;
            HookRegistration.CallScenarioPreMutated(structure, scenario, parts, true);
            origin.MutateScenarioWithExtensions(scenario, parts);

            return scenario;
        }

        protected virtual void ProcessBoons(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts)
        {
            foreach (BoonComponent boon in playwright.Boons)
            {
                boon.MutateScenarioWithExtensions(scenario, parts);
            }
        }

        // The way factions are handled is kinda ass. Should we even keep doing this?
        protected virtual void ProcessFactions(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts)
        {
            // Separate processing for the absence of the "(All Others)" faction, strip out all factions that weren't explicitly chosen
            if (!playwright.NeutralFactions.Any(fc => fc.Id == AllOtherFactions.ComponentId))
            {
                var factionsToKeep = FactionUtils.GetDefaultNeutralFactions()
                    .Where(factionDef => playwright.IsFactionSelectedAnywhere(factionDef))
                    .ToList();
                parts.Add(ScenPartUtils.MakeNoNeutralFactionsExceptPart(factionsToKeep));
            }
            if (!playwright.EnemyFactions.Any(fc => fc.Id == AllOtherFactions.ComponentId))
            {
                var factionsToKeep = FactionUtils.GetDefaultEnemyFactions()
                    .Where(factionDef => playwright.IsFactionSelectedAnywhere(factionDef))
                    .ToList();
                parts.Add(ScenPartUtils.MakeNoHostileFactionsExceptPart(factionsToKeep));
            }

            // If mechanoids/insectoids weren't chosen, add parts for that
            if (!playwright.EnemyFactions.Any(f => f.Id == InsectoidHiveFaction.ComponentId))
            {
                parts.Add(ScenPartUtils.MakeRemoveFactionPart(FactionDefOf.Insect));
                parts.Add(ScenPartUtils.MakeDisableIncidentPart(IncidentDefOf.Infestation));
                // There's an ideology-only incident called IncidentDefOf.Infestation_Jelly. Can someone let me know what this is? Ritual reward?
                // Either way, doesn't matter if we don't add it
            }
            if (!playwright.EnemyFactions.Any(f => f.Id == MechanoidHiveFaction.ComponentId))
            {
                parts.Add(ScenPartUtils.MakeRemoveFactionPart(FactionDefOf.Mechanoid));
                if (ModsConfig.RoyaltyActive)
                {
                    parts.Add(ScenPartUtils.MakeDisableIncidentPart(IncidentDefOf.MechCluster));
                }
            }

            // For any factions that remain, set their dispositions

            // Ally
            List<FactionComponent> allyFactions = playwright.AllyFactions
                .Where(fc => fc.Id != AllOtherFactions.ComponentId)
                .Where(f => f.FactionDef != null)
                .ToList();

            foreach (FactionComponent allyFaction in allyFactions)
            {
                if (allyFaction.AllowForcedDisposition && allyFaction.ForceDisposition)
                {
                    parts.Add(ScenPartUtils.MakeFactionForcedGoodwillPart(allyFaction.FactionDef, 100));
                }
                else
                {
                    parts.Add(ScenPartUtils.MakeFactionNaturalGoodwillPart(allyFaction.FactionDef, 80));
                }
                allyFaction.MutateScenarioWithExtensions(scenario, parts);
            }

            // Neutral
            List<FactionComponent> neutralFactions = playwright.NeutralFactions
                .Where(fc => fc.Id != AllOtherFactions.ComponentId)
                .Where(f => f.FactionDef != null)
                .ToList();

            foreach (FactionComponent neutralFaction in neutralFactions)
            {
                if (neutralFaction.AllowForcedDisposition && neutralFaction.ForceDisposition)
                {
                    parts.Add(ScenPartUtils.MakeFactionForcedGoodwillPart(neutralFaction.FactionDef, 0));
                }
                else
                {
                    parts.Add(ScenPartUtils.MakeFactionNaturalGoodwillPart(neutralFaction.FactionDef, 0));
                }
                neutralFaction.MutateScenarioWithExtensions(scenario, parts);
            }

            // Hostile
            List<FactionComponent> enemyFactions = playwright.EnemyFactions
                .Where(fc => fc.Id != AllOtherFactions.ComponentId && fc.Id != InsectoidHiveFaction.ComponentId && fc.Id != MechanoidHiveFaction.ComponentId)
                .Where(f => f.FactionDef != null)
                .ToList();

            foreach (FactionComponent enemyFaction in enemyFactions)
            {
                if (enemyFaction.AllowForcedDisposition && enemyFaction.ForceDisposition)
                {
                    parts.Add(ScenPartUtils.MakeFactionForcedGoodwillPart(enemyFaction.FactionDef, -100));
                }
                else
                {
                    parts.Add(ScenPartUtils.MakeFactionNaturalGoodwillPart(enemyFaction.FactionDef, -80));
                }
                enemyFaction.MutateScenarioWithExtensions(scenario, parts);
            }
        }

        protected virtual void ProcessWinConditions(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts)
        {
            // If ship wasn't chosen, disable the journey offer quest.
            // Not being allowed to start the ship is a separate patch,
            // it should still be researchable and buildable for the reactor and mod compatibility reasons.
            if (!playwright.WinConditions.Any(wc => wc.Id == ShipWinCondition.ComponentId))
            {
                // Disable journey offer quest-giver incident
                parts.Add(ScenPartUtils.MakeDisableIncidentPart(DefOfs.IncidentDefOf.GiveQuest_EndGame_ShipEscape));
                // Disable the ship startup sequence (handled in patches separately)
                parts.Add(ScenPartUtils.MakeDisableShipStartupPart());
            }

            // If Royal Ascent wasn't chosen, disable the quest-giver incident
            if (ModsConfig.RoyaltyActive && !playwright.WinConditions.Any(wc => wc.Id == RoyalAscentWinCondition.ComponentId))
            {
                parts.Add(ScenPartUtils.MakeDisableIncidentPart(DefOfs.IncidentDefOf.GiveQuest_EndGame_RoyalAscent));
            }

            // If Archonexus wasn't chosen, disable the quest-giver incident
            if (ModsConfig.IdeologyActive && !playwright.WinConditions.Any(wc => wc.Id == ArchonexusWinCondition.ComponentId))
            {
                parts.Add(ScenPartUtils.MakeDisableIncidentPart(DefOfs.IncidentDefOf.GiveQuest_EndGame_ArchonexusVictory));
            }

            // Process all other win conditions
            foreach (WinConditionComponent winCondition in playwright.WinConditions)
            {
                winCondition.MutateScenarioWithExtensions(scenario, parts);
            }
        }

        protected virtual void ProcessSpecialConditions(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts)
        {
            foreach (SpecialConditionComponent specialCondition in playwright.SpecialConditions)
            {
                specialCondition.MutateScenarioWithExtensions(scenario, parts);
            }
        }

        /// <summary>
        /// Adds the player's custom ScenParts, after everything else (including hooks).
        /// This is intentionally done after most of the hooks because this is meant to be equivalent to modifying the scenario later by hand.
        /// </summary>
        protected virtual void ProcessCustomScenParts(PlaywrightStructure playwright, Scenario scenario, List<ScenPart> parts)
        {
            // Copies, so that editing the Playwright afterwards doesn't change a scenario that was already made
            List<ScenPart> customParts = playwright.CustomScenParts
                .Select(part => part.CopyForEditing())
                .ToList();
            parts.AddRange(customParts);

            foreach (ScenPart customPart in customParts)
            {
                string conflict = CustomScenPartUtils.GetConflict(customPart, scenario.AllParts);
                if (conflict != null)
                {
                    throw new PlaywrightBuilderException(conflict, playwright);
                }
            }
        }

        protected virtual Scenario GenerateDefaultScenario(PlaywrightStructure playwright)
        {
            Scenario scenario = null;
            OriginComponent origin = playwright.Origin;
            if (origin.BasedOnScenario != null)
            {
                scenario = origin.BasedOnScenario.scenario?.CopyForEditing();
            }
            else
            {
                scenario = GenerateDefaultishScenario();
            }

            if (scenario == null)
            {
                throw new PlaywrightBuilderException($"Unable to get a base scenario from the selected Playwright's origin. Origin was '{origin.Id}'.", playwright);
            }

            scenario.Category = ScenarioCategory.CustomLocal;
            // Set name, description and summary from Playwright if provided, otherwise use default from origin
            if (!string.IsNullOrWhiteSpace(playwright.Name))
            {
                scenario.name = playwright.Name;
            }
            else
            {
                scenario.name = "Playwright.ScenarioNamePrefix".Translate().ToString() + NameGenerator.GenerateName(RulePackDefOf.NamerScenario, null, false, null, null, null);
            }
            if (!string.IsNullOrWhiteSpace(playwright.Description))
            {
                scenario.description = playwright.Description;
            }
            else
            {
                scenario.description = origin.DescriptionTranslated;
            }
            if (!string.IsNullOrWhiteSpace(playwright.DescriptionShort))
            {
                scenario.summary = playwright.DescriptionShort;
            }
            else
            {
                scenario.summary = origin.DescriptionShortTranslated;
            }

            FieldInfo partsInfo = AccessTools.Field(typeof(Scenario), "parts");
            List<ScenPart> parts = (List<ScenPart>)partsInfo.GetValue(scenario);

            // Change the game start dialog IF it has been provided, otherwise we'll just leave it as-is
            if (!string.IsNullOrWhiteSpace(playwright.GameStartDialogText))
            {
                ScenPart_GameStartDialog dialogPart = parts
                    .Where(part => part.def == DefOfs.ScenPartDefOf.GameStartDialog)
                    .Cast<ScenPart_GameStartDialog>()
                    .FirstOrDefault();

                if (dialogPart == null)
                {
                    dialogPart = ScenPartUtils.MakeGameStartDialogPart(playwright.GameStartDialogText, null, SoundDefOf.GameStartSting);
                    parts.Add(dialogPart);
                }
                else
                {
                    FieldInfo textInfo = AccessTools.Field(typeof(ScenPart_GameStartDialog), "text");
                    textInfo.SetValue(dialogPart, playwright.GameStartDialogText);

                    FieldInfo textKeyInfo = AccessTools.Field(typeof(ScenPart_GameStartDialog), "textKey");
                    textKeyInfo.SetValue(dialogPart, null);
                }
            }

            // Set player faction
            if (origin.PlayerFaction != null)
            {
                FieldInfo playerFactionInfo = AccessTools.Field(typeof(Scenario), "playerFaction");
                ScenPart_PlayerFaction playerFactionPart = (ScenPart_PlayerFaction)playerFactionInfo.GetValue(scenario);

                FieldInfo playerFactionPartFactionInfo = AccessTools.Field(typeof(ScenPart_PlayerFaction), "factionDef");
                playerFactionPartFactionInfo.SetValue(playerFactionPart, origin.PlayerFaction);
            }

            // Selectable pawn count (3 out of 8, etc)
            if (origin.StartingColonistsSelectable != null || origin.StartingColonistsTotal != null)
            {
                ScenPart_ConfigPage_ConfigureStartingPawns startingPawnsConfigurePart = (ScenPart_ConfigPage_ConfigureStartingPawns)parts
                    .First(p => p.def == ScenPartDefOf.ConfigPage_ConfigureStartingPawns);
                if (origin.StartingColonistsSelectable != null)
                {
                    startingPawnsConfigurePart.pawnCount = origin.StartingColonistsSelectable.Value;
                }
                if (origin.StartingColonistsTotal != null)
                {
                    startingPawnsConfigurePart.pawnChoiceCount = origin.StartingColonistsTotal.Value;
                }
            }

            // Arrival method (Crashland in pods, be already standing, gravship, etc)
            if (origin.ArrivalMethod != null)
            {
                ScenPart_PlayerPawnsArriveMethod pawnArriveMethodPart = (ScenPart_PlayerPawnsArriveMethod)parts
                    .First(part => part.def == ScenPartDefOf.PlayerPawnsArriveMethod);

                FieldInfo arrivalMethodInfo = AccessTools.Field(typeof(ScenPart_PlayerPawnsArriveMethod), "method");
                arrivalMethodInfo.SetValue(pawnArriveMethodPart, origin.ArrivalMethod.Value);
            }

            return scenario;
        }

        /// <summary>
        /// Generate a barebones "default-ish" Scenario.
        /// This scenario is based on Naked Brutality, but without the naked or no possessions parts.
        /// </summary>
        public virtual Scenario GenerateDefaultishScenario()
        {
            Scenario scenario = DefOfs.ScenarioDefOf.NakedBrutality.scenario.CopyForEditing();

            FieldInfo partsInfo = AccessTools.Field(typeof(Scenario), "parts");
            List<ScenPart> parts = partsInfo.GetValue(scenario) as List<ScenPart>;

            parts.RemoveAll(part =>
                part.def == DefOfs.ScenPartDefOf.Naked
                || part.def == DefOfs.ScenPartDefOf.NoPossessions
            );

            return scenario;
        }
    }
}
