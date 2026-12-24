using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Extensions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Verse;

namespace Rokk.Playwright.Components.Origins
{
    /// <summary>
    /// Defines the starting point of the scenario.
    /// Usually, an Origin is a starting scenario + default components (like boons or factions).
    /// However, origins do not need to be based on a scenario.
    /// </summary>
    public abstract class OriginComponent : PlaywrightComponent
    {
        /// <summary>
        /// The scenario that this origin uses as a base to copy everything from.
        /// Defaults to null, which results in a "default-ish" scenario (Naked Brutality, but without the naked/no possessions part).
        /// Basing your Origin on a (hidden) scenario is recommended.
        /// </summary>
        public virtual ScenarioDef BasedOnScenario => null;
        /// <summary>
        /// How many colonists you can select at the start screen to take with you.
        /// If null, uses the one from <see cref="BasedOnScenario"/>.
        /// </summary>
        public virtual int? StartingColonistsSelectable => null;
        /// <summary>
        /// How many colonist choices are available to you total.
        /// If null, uses the one from <see cref="BasedOnScenario"/>.
        /// </summary>
        public virtual int? StartingColonistsTotal => null;
        /// <summary>
        /// How your colonists arrive on the planet.
        /// If null, uses the one from <see cref="BasedOnScenario"/>.
        /// </summary>
        public virtual PlayerPawnsArriveMethod? ArrivalMethod => null;
        /// <summary>
        /// How your colonists will actually arrive: <see cref="ArrivalMethod"/> if set, otherwise the one from <see cref="BasedOnScenario"/>.
        /// Null if neither of them has one.
        /// </summary>
        public virtual PlayerPawnsArriveMethod? EffectiveArrivalMethod => ArrivalMethod ?? ScenPartUtils.GetArrivalMethod(BasedOnScenario?.scenario?.AllParts);
        /// <summary>
        /// Whether the starting map is in space (such as in orbit). By default, checks the forced map of <see cref="BasedOnScenario"/>.
        /// </summary>
        public virtual bool StartsInSpace => ScenPartUtils.StartsInSpace(BasedOnScenario?.scenario?.AllParts);
        /// <summary>
        /// What the starting faction of the player is when they start the scenario (new arrivals, new tribe etc).
        /// If null, uses the one from <see cref="BasedOnScenario"/>.
        /// Recommended to be <see cref="FactionDefOf.PlayerColony"/> in most cases.
        /// </summary>
        public virtual FactionDef PlayerFaction => null;

        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Boons.
        /// </summary>
        public virtual List<BoonComponent> DefaultBoons => new List<BoonComponent>();
        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Factions as Allies.
        /// </summary>
        public virtual List<FactionComponent> DefaultAllies => new List<FactionComponent>();
        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Factions as Neutrals.
        /// </summary>
        public virtual List<FactionComponent> DefaultNeutrals => new List<FactionComponent>();
        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Factions as Enemies.
        /// </summary>
        public virtual List<FactionComponent> DefaultEnemies => new List<FactionComponent>();
        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Win Conditions.
        /// </summary>
        public virtual List<WinConditionComponent> DefaultWinConditions => new List<WinConditionComponent>();
        /// <summary>
        /// If not empty, selecting this Origin will also auto-set the specified Special Conditions.
        /// </summary>
        public virtual List<SpecialConditionComponent> DefaultSpecialConditions => new List<SpecialConditionComponent>();

        /// <summary>
        /// By default, true if <see cref="BasedOnScenario"/> has a forced map.
        /// </summary>
        public override bool ReplacesStartingMap => ScenPartUtils.HasForcedMap(BasedOnScenario?.scenario?.AllParts);

        public override string Description => BasedOnScenario != null ? "-" : base.Description;
        public override string DescriptionTranslated => BasedOnScenario != null ? BasedOnScenario.scenario.description : base.DescriptionTranslated;

        /// <summary>
        /// Summary is used for summarizing the starting conditions (your faction is new arrivals, start with X, you're enemies with Y, etc).
        /// If <see cref="BasedOnScenario"/> is not null, defaults to that scenario's summary text.
        /// If your Origin is not based on a scenario, you will have to provide a summary text.
        /// </summary>
        public virtual string SummaryTranslated => BasedOnScenario != null ? PlaywrightUtils.GetScenarioSummary(BasedOnScenario.scenario) : ("Playwright.Components." + this.Id + ".Summary").Translate().ToString();

        // TODO: Do we still want this? I feel like we should try to make this work
        public virtual string SuggestedIdeo => "Playwright.Components." + this.Id + ".SuggestedIdeo";
        public virtual string SuggestedIdeoTranslated => SuggestedIdeo.Translate();

        /// <summary>
        /// Used for the Scenario's tagline, underneath the name ("3 crashlanded survivors.").
        /// If null, the base scenario's tagline is used.
        /// </summary>
        public override string DescriptionShortTranslated => BasedOnScenario != null ? BasedOnScenario.scenario.summary : base.DescriptionShortTranslated;

        /// <summary>
        /// Get the tech level of the current origin.
        /// Read-only, used to display the tech level in the Origin selection screen.
        /// Actual ingame tech level is based on the player faction's tech level.
        /// </summary>
        /// I'm not a rocket scientist. I'm not going to mess with tech levels, as tempting as it is to add a selector for it.
        /// Add a selector to override the player faction instead? I'll leave that up to the origins if they want to.
        public virtual TechLevel TechLevel
        {
            get
            {
                FactionDef playerFaction = PlayerFaction;
                if (playerFaction != null)
                {
                    return playerFaction.techLevel;
                }
                ScenarioDef basedOnScenario = BasedOnScenario;
                if (basedOnScenario != null)
                {
                    ScenPart_PlayerFaction playerFactionPart = basedOnScenario.scenario.AllParts
                        .Where(part => part.def == ScenPartDefOf.PlayerFaction)
                        .Cast<ScenPart_PlayerFaction>()
                        .FirstOrDefault();
                    if (playerFactionPart == null)
                    {
                        return TechLevel.Undefined;
                    }
                    FieldInfo factionDefInfo = AccessTools.Field(typeof(ScenPart_PlayerFaction), "factionDef");
                    playerFaction = factionDefInfo.GetValue(playerFactionPart) as FactionDef;
                    if (playerFaction == null)
                    {
                        return TechLevel.Undefined;
                    }
                    return playerFaction.techLevel;
                }
                return TechLevel.Undefined;
            }
        }

        /// <summary>
        /// Contents that come before the origin content.
        /// Useful for creating settings that might completely change the description (like ImportOrigin).
        /// </summary>
        /// <param name="originContentListing">The listing that the origin contents are drawing in.</param>
        public virtual void DoPreContents(Listing_AutoFitVertical originContentListing)
        {

        }

        /// <summary>
        /// Additional content for the origin that come after the origin content, like flavor text.
        /// By default, this lists out the origin's tech level, and its extra default-selected boons/factions/etc.
        /// </summary>
        /// <param name="originContentListing">The listing that the origin contents are drawing in.</param>
        public virtual void DoAdditionalContents(Listing_AutoFitVertical originContentListing)
        {
            originContentListing.Label("Playwright.TechLevel".Translate() + " " + this.TechLevel.Translate());

            var defaultBoons = OriginDefaultsRegistration.GetDefaultBoons(Id)
                .ExecuteFuncs()
                .Union(DefaultBoons)
                .ToList();
            if (defaultBoons.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultBoons".Translate());
                foreach (BoonComponent boon in defaultBoons)
                {
                    sb.Append(Environment.NewLine + "- " + boon.NameTranslated);
                }
                originContentListing.Label(sb.ToString());
            }

            List<FactionComponent> defaultAllies = OriginDefaultsRegistration.GetDefaultAllies(Id)
                .ExecuteFuncs()
                .Union(DefaultAllies)
                .ToList();
            if (defaultAllies.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultAllies".Translate());
                foreach (FactionComponent faction in defaultAllies)
                {
                    sb.Append(Environment.NewLine + "- " + (faction.FactionDef?.LabelCap.ToString() ?? faction.NameTranslated));
                }
                originContentListing.Label(sb.ToString());
            }

            List<FactionComponent> defaultNeutrals = OriginDefaultsRegistration.GetDefaultNeutrals(Id)
                .ExecuteFuncs()
                .Union(DefaultNeutrals)
                .ToList();
            if (defaultNeutrals.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultNeutrals".Translate());
                foreach (FactionComponent faction in defaultNeutrals)
                {
                    sb.Append(Environment.NewLine + "- " + (faction.FactionDef?.LabelCap.ToString() ?? faction.NameTranslated));
                }
                originContentListing.Label(sb.ToString());
            }

            List<FactionComponent> defaultEnemies = OriginDefaultsRegistration.GetDefaultEnemies(Id)
                .ExecuteFuncs()
                .Union(DefaultEnemies)
                .ToList();
            if (defaultEnemies.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultEnemies".Translate());
                foreach (FactionComponent faction in defaultEnemies)
                {
                    sb.Append(Environment.NewLine + "- " + (faction.FactionDef?.LabelCap.ToString() ?? faction.NameTranslated));
                }
                originContentListing.Label(sb.ToString());
            }

            List<WinConditionComponent> defaultWinConditions = OriginDefaultsRegistration.GetDefaultWinConditions(Id)
                .ExecuteFuncs()
                .Union(DefaultWinConditions)
                .ToList();
            if (defaultWinConditions.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultWinConditions".Translate());
                foreach (WinConditionComponent winCondition in defaultWinConditions)
                {
                    sb.Append(Environment.NewLine + "- " + winCondition.NameTranslated);
                }
                originContentListing.Label(sb.ToString());
            }

            List<SpecialConditionComponent> defaultSpecialConditions = OriginDefaultsRegistration.GetDefaultSpecialConditions(Id)
                .ExecuteFuncs()
                .Union(DefaultSpecialConditions)
                .ToList();
            if (defaultSpecialConditions.Count > 0)
            {
                StringBuilder sb = new StringBuilder("Playwright.DefaultSpecialConditions".Translate());
                foreach (SpecialConditionComponent specialCondition in defaultSpecialConditions)
                {
                    sb.Append(Environment.NewLine + "- " + specialCondition.NameTranslated);
                }
                originContentListing.Label(sb.ToString());
            }
        }

        /// <summary>
        /// Settings for the origin.
        /// </summary>
        /// <param name="originContentListing">The listing that the origin contents are drawing in.</param>
        public virtual void DoSettingsContents(Listing_AutoFitVertical originContentListing)
        {

        }

        /// <summary>
        /// Checks whether a scenario that is being imported was made from this origin.
        /// Returns the remaining parts that belong to this origin, or null if it doesn't match.
        /// The origin with the largest match is used, if none match, the scenario is imported into a <see cref="CustomOrigin"/>.
        /// </summary>
        /// <remarks>
        /// By default, matches if every part this origin generates (with its default settings) is in the scenario, unchanged,
        /// and the scenario has the exact same planet layers. Extra parts are fine, other components or custom parts take those.
        /// Origins that aren't based on a scenario never match by default.
        /// If your origin has settings, you can override this (and <see cref="FinishImport(ScenarioImportContext)"/>) to match other settings too.
        /// </remarks>
        public virtual List<ScenPart> MatchImport(ScenarioImportContext context)
        {
            if (BasedOnScenario?.scenario == null)
            {
                return null;
            }

            Scenario originScenario = new PlaywrightBuilder().MakeOriginScenario(this);
            List<ScenPart> originParts = originScenario.AllParts
                .Where(part => part != null && part.def != DefOfs.ScenPartDefOf.GameStartDialog)
                .ToList();

            // Planet layers have to match exactly: any extra layer would need the whole layer setup to change
            if (!ScenPartFingerprint.SameParts(originParts.Where(part => part is ScenPart_PlanetLayer), context.RemainingParts.Where(part => part is ScenPart_PlanetLayer)))
            {
                return null;
            }

            return context.FindRemaining(originParts);
        }

        /// <summary>
        /// Called after this origin was chosen for an imported scenario and its parts from <see cref="MatchImport(ScenarioImportContext)"/> were claimed.
        /// </summary>
        public virtual void FinishImport(ScenarioImportContext context)
        {

        }

        // These static getter methods are kind of beans
        public static List<OriginComponent> GetAvailableOrigins()
        {
            var result = new List<OriginComponent>();

            var playwrightOrigins = new List<OriginComponent>()
            {
                // Base game
                new CrashlandedOrigin(),
                new TribalOrigin(),
                new RichExplorerOrigin(),
                new NakedBrutalityOrigin(),

                // DLC
                new MechanitorOrigin(),
                new SanguophageOrigin(),
                new AnomalyOrigin(),
                new GravshipOrigin(),

                // Playwright
                new EmpireOrigin()
            };

            foreach (OriginComponent origin in playwrightOrigins)
            {
                if (origin.IsAvailable)
                {
                    result.Add(origin);
                }
            }

            // Stuff from addons
            // Registered components are single shared instances, hand out a copy so that settings don't leak between editor sessions
            foreach (OriginComponent origin in ComponentRegistration.Origins)
            {
                if (origin.IsAvailable)
                {
                    result.Add(ScribeUtils.DeepCopy(origin) ?? origin);
                }
            }

            // Custom origin, should always be at the bottom
            result.Add(new CustomOrigin());

            // The old Import origin is no longer offered, the Import button replaces it.
            // Saved Playwrights that use it can still be loaded and edited.

            return result;
        }
    }
}
