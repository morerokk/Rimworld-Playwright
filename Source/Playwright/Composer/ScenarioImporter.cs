using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Components;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.Composer
{
    /// <summary>
    /// Turns an existing scenario into a Playwright, decomposing it into an origin and components where possible.
    /// Parts that no component recognizes are kept as custom parts.
    /// </summary>
    /// <remarks>
    /// Order of operations:
    /// 1. Texts (name, descriptions, game start dialog)
    /// 2. Origin: an existing origin if the scenario contains its parts exactly, otherwise a pre-filled Custom origin
    /// 3. Parts that the builder generates by itself for absent win conditions and factions
    /// 4. Components, by <see cref="PlaywrightComponent.ImportPriority"/>, through <see cref="PlaywrightComponent.TryImport(ScenarioImportContext)"/>
    /// 5. The Custom origin's starting/scattered items
    /// 6. Addon hooks
    /// 7. Leftovers become custom parts, then the result is checked against the original scenario
    /// </remarks>
    public class ScenarioImporter
    {
        private static readonly FieldInfo IncidentField = AccessTools.Field(typeof(ScenPart_IncidentBase), "incident");
        private static readonly FieldInfo DialogTextField = AccessTools.Field(typeof(ScenPart_GameStartDialog), "text");
        private static readonly FieldInfo DialogTextKeyField = AccessTools.Field(typeof(ScenPart_GameStartDialog), "textKey");

        public virtual ScenarioImportResult Import(Scenario source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            PlaywrightStructure structure = PlaywrightStructure.CreateDefault();
            // Default boons and special conditions (added by addons for a new playwright) only belong in the import if the scenario has them,
            // in which case the components claim them back below. Default factions and win conditions stay: their absence is what the builder generates parts for.
            structure.Boons.Clear();
            structure.SpecialConditions.Clear();
            var context = new ScenarioImportContext(source, structure);

            ImportTexts(context);
            ImportOrigin(context);
            ImportImpliedWinConditions(context);
            ImportFactions(context);
            ImportComponents(context);

            if (structure.Origin is CustomOrigin customOrigin)
            {
                customOrigin.ImportItems(context);
            }

            HookRegistration.CallScenarioImported(context);

            ImportLeftovers(context);

            var result = new ScenarioImportResult()
            {
                Structure = structure,
                SourceName = source.name,
                Notes = context.Notes
            };
            Validate(context, result);
            return result;
        }

        protected virtual void ImportTexts(ScenarioImportContext context)
        {
            Scenario source = context.Source;
            PlaywrightStructure structure = context.Structure;
            structure.Name = source.name;
            structure.DescriptionShort = source.summary;
            structure.Description = source.description;
            structure.GameStartDialogText = null;

            ScenPart_GameStartDialog dialogPart = context.RemainingOfDef<ScenPart_GameStartDialog>(DefOfs.ScenPartDefOf.GameStartDialog).FirstOrDefault();
            if (dialogPart != null)
            {
                string text = DialogTextField.GetValue(dialogPart) as string;
                string textKey = DialogTextKeyField.GetValue(dialogPart) as string;
                if (text.NullOrEmpty() && !textKey.NullOrEmpty())
                {
                    text = textKey.Translate();
                }
                structure.GameStartDialogText = text;
                context.Consume(dialogPart);
            }
        }

        protected virtual void ImportOrigin(ScenarioImportContext context)
        {
            OriginComponent bestOrigin = null;
            List<ScenPart> bestMatch = null;
            foreach (OriginComponent origin in OriginComponent.GetAvailableOrigins())
            {
                if (origin is CustomOrigin || origin is ImportOrigin)
                {
                    continue;
                }

                List<ScenPart> match;
                try
                {
                    match = origin.MatchImport(context);
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Playwright] Origin {origin.Id} threw an error while being matched against an imported scenario: {ex}");
                    continue;
                }

                if (match != null && (bestMatch == null || match.Count > bestMatch.Count))
                {
                    bestOrigin = origin;
                    bestMatch = match;
                }
            }

            if (bestOrigin != null)
            {
                context.Structure.Origin = bestOrigin;
                context.Consume(bestMatch);
                bestOrigin.FinishImport(context);
                ImportOriginExtensions(context);
                return;
            }

            var customOrigin = new CustomOrigin();
            context.Structure.Origin = customOrigin;
            customOrigin.ImportStructure(context);
            ImportOriginExtensions(context);
        }

        private static void ImportOriginExtensions(ScenarioImportContext context)
        {
            context.Structure.Origin.ImportExtensions(context);
            // Extensions can change what the origin generates
            context.InvalidateOriginScenario();
        }

        /// <summary>
        /// The builder disables quests and the ship for win conditions that were not chosen. Turn those parts back into absent win conditions.
        /// </summary>
        protected virtual void ImportImpliedWinConditions(ScenarioImportContext context)
        {
            List<WinConditionComponent> winConditions = context.Structure.WinConditions;

            // The ship win condition only counts as absent if both of the parts the builder adds for it are there.
            // Disabling just the quest still lets the player launch a ship, which the Playwright can't express otherwise.
            ScenPart shipQuestPart = FindDisableIncidentPart(context, DefOfs.IncidentDefOf.GiveQuest_EndGame_ShipEscape);
            ScenPart shipStartupPart = context.RemainingOfDef<ScenPart>(DefOfs.ScenPartDefOf.Playwright_DisableShipStartup).FirstOrDefault();
            if (shipQuestPart != null && shipStartupPart != null && winConditions.Any(wc => wc.Id == ShipWinCondition.ComponentId))
            {
                winConditions.RemoveAll(wc => wc.Id == ShipWinCondition.ComponentId);
                context.Consume(shipQuestPart);
                context.Consume(shipStartupPart);
            }

            if (ModsConfig.RoyaltyActive)
            {
                ScenPart royalAscentPart = FindDisableIncidentPart(context, DefOfs.IncidentDefOf.GiveQuest_EndGame_RoyalAscent);
                if (royalAscentPart != null && winConditions.Any(wc => wc.Id == RoyalAscentWinCondition.ComponentId))
                {
                    winConditions.RemoveAll(wc => wc.Id == RoyalAscentWinCondition.ComponentId);
                    context.Consume(royalAscentPart);
                }
            }

            if (ModsConfig.IdeologyActive)
            {
                ScenPart archonexusPart = FindDisableIncidentPart(context, DefOfs.IncidentDefOf.GiveQuest_EndGame_ArchonexusVictory);
                if (archonexusPart != null && winConditions.Any(wc => wc.Id == ArchonexusWinCondition.ComponentId))
                {
                    winConditions.RemoveAll(wc => wc.Id == ArchonexusWinCondition.ComponentId);
                    context.Consume(archonexusPart);
                }
            }
        }

        /// <summary>
        /// Reverses what <see cref="PlaywrightBuilder"/> does for factions. Scenarios not made by Playwright normally have none of these parts,
        /// in which case the default factions (everyone at their normal relations) stay as they are.
        /// </summary>
        protected virtual void ImportFactions(ScenarioImportContext context)
        {
            PlaywrightStructure structure = context.Structure;

            // Insects and mechanoids left out
            RemoveFaction removeInsectsPart = FindRemoveFactionPart(context, FactionDefOf.Insect);
            ScenPart noInfestationsPart = FindDisableIncidentPart(context, RimWorld.IncidentDefOf.Infestation);
            if (removeInsectsPart != null && noInfestationsPart != null)
            {
                structure.EnemyFactions.RemoveAll(f => f.Id == InsectoidHiveFaction.ComponentId);
                context.Consume(removeInsectsPart);
                context.Consume(noInfestationsPart);
            }

            RemoveFaction removeMechanoidsPart = FindRemoveFactionPart(context, FactionDefOf.Mechanoid);
            ScenPart noMechClustersPart = ModsConfig.RoyaltyActive ? FindDisableIncidentPart(context, RimWorld.IncidentDefOf.MechCluster) : null;
            if (removeMechanoidsPart != null && (!ModsConfig.RoyaltyActive || noMechClustersPart != null))
            {
                structure.EnemyFactions.RemoveAll(f => f.Id == MechanoidHiveFaction.ComponentId);
                context.Consume(removeMechanoidsPart);
                if (noMechClustersPart != null)
                {
                    context.Consume(noMechClustersPart);
                }
            }

            // Specific factions, by the goodwill the builder gives them
            List<FactionComponent> availableFactions = FactionComponent.GetAvailableFactions();
            List<FactionGoodwill> goodwillParts = context.RemainingParts
                .Where(part => part.def == DefOfs.ScenPartDefOf.Playwright_FactionNaturalGoodwill || part.def == DefOfs.ScenPartDefOf.Playwright_FactionForcedGoodwill)
                .OfType<FactionGoodwill>()
                .ToList();
            foreach (FactionGoodwill goodwillPart in goodwillParts)
            {
                FactionDef factionDef = goodwillPart.FactionToAffect;
                if (factionDef == null || structure.IsFactionSelectedAnywhere(factionDef))
                {
                    continue;
                }

                bool forced = goodwillPart.def == DefOfs.ScenPartDefOf.Playwright_FactionForcedGoodwill;
                List<FactionComponent> targetList = GetFactionListForGoodwill(structure, goodwillPart.Goodwill, forced);
                if (targetList == null)
                {
                    continue;
                }

                FactionComponent factionComponent = MakeFactionComponent(availableFactions, factionDef);
                if (forced && !factionComponent.AllowForcedDisposition)
                {
                    continue;
                }
                factionComponent.ForceDisposition = forced;

                targetList.Add(factionComponent);
                context.Consume(goodwillPart);
                factionComponent.ImportExtensions(context);
            }

            // "All others" left out of a group removes every faction of that group that wasn't chosen.
            // Done after the specific factions, because the builder keeps exactly the chosen ones: the part is only claimed if it lists those.
            NoFactionsExcept noNeutralPart = context.RemainingOfDef<NoFactionsExcept>(DefOfs.ScenPartDefOf.Playwright_NoNeutralFactionsExcept).FirstOrDefault();
            if (noNeutralPart != null && KeepsExactly(noNeutralPart, FactionUtils.GetDefaultNeutralFactions(), structure))
            {
                structure.NeutralFactions.RemoveAll(f => f.Id == AllOtherFactions.ComponentId);
                context.Consume(noNeutralPart);
            }
            NoFactionsExcept noHostilePart = context.RemainingOfDef<NoFactionsExcept>(DefOfs.ScenPartDefOf.Playwright_NoHostileFactionsExcept).FirstOrDefault();
            if (noHostilePart != null && KeepsExactly(noHostilePart, FactionUtils.GetDefaultEnemyFactions(), structure))
            {
                structure.EnemyFactions.RemoveAll(f => f.Id == AllOtherFactions.ComponentId);
                context.Consume(noHostilePart);
            }
        }

        /// <summary>
        /// Whether a "no factions except" part keeps exactly the factions that <see cref="PlaywrightBuilder"/> would keep for this structure.
        /// </summary>
        protected virtual bool KeepsExactly(NoFactionsExcept part, IEnumerable<FactionDef> groupFactions, PlaywrightStructure structure)
        {
            var expected = new HashSet<FactionDef>(groupFactions.Where(factionDef => structure.IsFactionSelectedAnywhere(factionDef)));
            var actual = new HashSet<FactionDef>((part.ExceptFactions ?? new List<FactionDef>()).Where(factionDef => factionDef != null));
            return expected.SetEquals(actual);
        }

        protected virtual List<FactionComponent> GetFactionListForGoodwill(PlaywrightStructure structure, int goodwill, bool forced)
        {
            // Mirrors the goodwill values used in PlaywrightBuilder.ProcessFactions
            if (goodwill == (forced ? 100 : 80))
            {
                return structure.AllyFactions;
            }
            if (goodwill == 0)
            {
                return structure.NeutralFactions;
            }
            if (goodwill == (forced ? -100 : -80))
            {
                return structure.EnemyFactions;
            }
            return null;
        }

        protected virtual FactionComponent MakeFactionComponent(List<FactionComponent> availableFactions, FactionDef factionDef)
        {
            // Prefer a dedicated component for this faction (from an addon), otherwise a generic one
            FactionComponent dedicated = availableFactions.FirstOrDefault(f =>
                !(f is SpecificFaction) && !(f is AllOtherFactions) && !(f is InsectoidHiveFaction) && !(f is MechanoidHiveFaction)
                && f.FactionDef == factionDef);
            if (dedicated != null)
            {
                FactionComponent copy = ScribeUtils.DeepCopy(dedicated);
                if (copy != null)
                {
                    return copy;
                }
            }

            return new SpecificFaction()
            {
                Faction = factionDef
            };
        }

        protected virtual void ImportComponents(ScenarioImportContext context)
        {
            PlaywrightStructure structure = context.Structure;
            var candidates = new List<(PlaywrightComponent Component, Action Add)>();

            // Every component is added once: one that is already there is replaced by the imported one
            foreach (BoonComponent boon in BoonComponent.GetAvailableBoons())
            {
                candidates.Add((boon, () =>
                {
                    structure.Boons.RemoveAll(b => b.Id == boon.Id);
                    structure.Boons.Add(boon);
                }));
            }
            foreach (WinConditionComponent winCondition in WinConditionComponent.GetAvailableWinConditions())
            {
                candidates.Add((winCondition, () =>
                {
                    structure.WinConditions.RemoveAll(wc => wc.Id == winCondition.Id);
                    structure.WinConditions.Add(winCondition);
                }));
            }
            foreach (SpecialConditionComponent specialCondition in SpecialConditionComponent.GetAvailableSpecialConditions())
            {
                candidates.Add((specialCondition, () =>
                {
                    structure.SpecialConditions.RemoveAll(sc => sc.Id == specialCondition.Id);
                    structure.SpecialConditions.Add(specialCondition);
                }));
            }

            // OrderByDescending is stable, so components with the same priority keep the order they're listed in
            foreach (var candidate in candidates.OrderByDescending(c => c.Component.ImportPriority).ToList())
            {
                if (context.RemainingParts.Count == 0)
                {
                    break;
                }

                bool imported;
                try
                {
                    imported = candidate.Component.TryImport(context);
                }
                catch (Exception ex)
                {
                    Log.Warning($"[Playwright] Component {candidate.Component.Id} threw an error while importing a scenario, skipping it: {ex}");
                    continue;
                }

                if (imported)
                {
                    candidate.Component.ImportExtensions(context);
                    candidate.Add();
                }
            }
        }

        protected virtual void ImportLeftovers(ScenarioImportContext context)
        {
            foreach (ScenPart part in context.RemainingParts.ToList())
            {
                // The origin always takes care of these, but never let them end up as custom parts
                if (part is ScenPart_PlayerFaction || part.def == ScenPartDefOf.PlayerFaction)
                {
                    context.Consume(part);
                    continue;
                }

                // Parts copied from a scenario can share lists with it, make sure editing them can't change the original
                ScenPart copy = ScribeUtils.DeepCopy(part) ?? part;
                context.Structure.CustomScenParts.Add(copy);
                context.Consume(part);
            }
        }

        /// <summary>
        /// Builds the Playwright, drops custom parts that only duplicate generated ones, and lists how the result differs from the original.
        /// </summary>
        protected virtual void Validate(ScenarioImportContext context, ScenarioImportResult result)
        {
            PlaywrightStructure structure = context.Structure;
            var builder = new PlaywrightBuilder();
            List<ScenPart> sourceParts = GetComparableParts(context.Source);

            // Custom parts that the Playwright already generates by itself would only conflict with it
            try
            {
                List<ScenPart> generatedParts = GetComparableParts(builder.MakeScenarioWithoutCustomScenParts(structure, true));
                Dictionary<string, int> sourceCounts = ScenPartFingerprint.Count(sourceParts);
                Dictionary<string, int> generatedCounts = ScenPartFingerprint.Count(generatedParts);
                Dictionary<string, int> customCounts = ScenPartFingerprint.Count(structure.CustomScenParts);
                foreach (ScenPart customPart in structure.CustomScenParts.ToList())
                {
                    string fingerprint = ScenPartFingerprint.Of(customPart);
                    generatedCounts.TryGetValue(fingerprint, out int generated);
                    sourceCounts.TryGetValue(fingerprint, out int inSource);
                    customCounts.TryGetValue(fingerprint, out int custom);
                    if (generated > 0 && generated + custom > inSource)
                    {
                        structure.CustomScenParts.Remove(customPart);
                        customCounts[fingerprint] = custom - 1;
                    }
                }
            }
            catch (PlaywrightBuilderException)
            {
                // Reported below
            }
            catch (Exception ex)
            {
                // Also reported below, only skip removing the duplicates
                Log.Warning($"[Playwright] Error while checking an imported scenario for duplicate parts: {ex}");
            }

            result.CustomPartCount = structure.CustomScenParts.Count;

            Scenario rebuilt;
            try
            {
                rebuilt = builder.MakeScenario(structure, true);
            }
            catch (PlaywrightBuilderException ex)
            {
                result.BuildError = ex.Message;
                return;
            }
            catch (Exception ex)
            {
                Log.Error($"[Playwright] Error while building an imported scenario: {ex}");
                result.BuildError = ex.Message;
                return;
            }

            List<ScenPart> rebuiltParts = GetComparableParts(rebuilt);
            result.MissingParts = ScenPartFingerprint.Subtract(sourceParts, rebuiltParts).Select(GetPartLabel).ToList();
            result.AddedParts = ScenPartFingerprint.Subtract(rebuiltParts, sourceParts).Select(GetPartLabel).ToList();
        }

        /// <summary>
        /// All parts of a scenario that matter when comparing it to another one.
        /// The game start dialog is left out, its text is in the Summary tab and the builder recreates it from that.
        /// </summary>
        protected virtual List<ScenPart> GetComparableParts(Scenario scenario)
        {
            return scenario.AllParts
                .Where(part => part != null && part.def != DefOfs.ScenPartDefOf.GameStartDialog)
                .ToList();
        }

        protected static string GetPartLabel(ScenPart part)
        {
            try
            {
                return part.Label;
            }
            catch
            {
                return part.def?.LabelCap.ToString() ?? part.GetType().Name;
            }
        }

        protected static ScenPart FindDisableIncidentPart(ScenarioImportContext context, IncidentDef incident)
        {
            if (incident == null)
            {
                return null;
            }
            return context.RemainingOfDef<ScenPart_IncidentBase>(DefOfs.ScenPartDefOf.DisableIncident)
                .FirstOrDefault(part => IncidentField.GetValue(part) == incident);
        }

        protected static RemoveFaction FindRemoveFactionPart(ScenarioImportContext context, FactionDef faction)
        {
            return context.RemainingOfDef<RemoveFaction>(DefOfs.ScenPartDefOf.Playwright_RemoveFaction)
                .FirstOrDefault(part => part.Faction == faction);
        }

        /// <summary>
        /// The incident a DisableIncident or CreateIncident part is about.
        /// </summary>
        public static IncidentDef GetIncident(ScenPart_IncidentBase part)
        {
            return IncidentField.GetValue(part) as IncidentDef;
        }
    }

    /// <summary>
    /// The outcome of importing a scenario, for the import report.
    /// </summary>
    public class ScenarioImportResult
    {
        public PlaywrightStructure Structure;
        public string SourceName;
        public List<string> Notes = new List<string>();
        public int CustomPartCount;
        /// <summary>
        /// Labels of parts of the original scenario that are not in the Playwright's scenario.
        /// </summary>
        public List<string> MissingParts = new List<string>();
        /// <summary>
        /// Labels of parts in the Playwright's scenario that were not in the original scenario.
        /// </summary>
        public List<string> AddedParts = new List<string>();
        /// <summary>
        /// If the imported Playwright can't be built as-is, the reason why. Null if it can.
        /// </summary>
        public string BuildError;
    }
}
