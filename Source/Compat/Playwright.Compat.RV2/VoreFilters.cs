using RimVore2;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Compat.RV2
{
    // I was literally paid to do this, don't give me that look
    public enum VoreGoalFilter
    {
        Any,
        AnyFatal,
        AnyNonFatal,
        Specific
    }

    public enum VorePawnFilter
    {
        Any,
        Humanlike,
        Animal
    }

    /// <summary>
    /// Decides which finished vores count towards a vore win condition, and provides the shared UI bits for picking that.
    /// </summary>
    public class VoreFilter : IExposable
    {
        public VoreGoalFilter GoalFilter = VoreGoalFilter.Any;
        /// <summary>
        /// Only used if <see cref="GoalFilter"/> is <see cref="VoreGoalFilter.Specific"/>.
        /// </summary>
        public VoreGoalDef Goal;
        public VorePawnFilter PredatorFilter = VorePawnFilter.Any;
        public VorePawnFilter PreyFilter = VorePawnFilter.Any;
        /// <summary>
        /// If true, prey from the player's own faction (colonists, colony animals) don't count.
        /// Without this, colonists could reach the goal by eating each other.
        /// </summary>
        public bool ExcludeColonyPrey = true;

        public bool HasNullDefs => GoalFilter == VoreGoalFilter.Specific && Goal == null;

        public string GoalLabel
        {
            get
            {
                if (GoalFilter == VoreGoalFilter.Specific)
                {
                    return Goal != null ? Goal.LabelCap.ToString() : "Playwright.Compat.RV2.VoreFilter.ChooseGoal".Translate().ToString();
                }
                return ("Playwright.Compat.RV2.VoreFilter.Goal." + GoalFilter).Translate();
            }
        }

        public string PredatorLabel => ("Playwright.Compat.RV2.VoreFilter.Predator." + PredatorFilter).Translate();
        public string PreyLabel => ("Playwright.Compat.RV2.VoreFilter.Prey." + PreyFilter).Translate();

        /// <summary>
        /// Readable description, for use in summaries. Example: "Have colonists vore 25 humanlikes from outside the colony (Digest)"
        /// </summary>
        public string Describe(int amount)
        {
            string prey = ("Playwright.Compat.RV2.VoreFilter.PreySummary." + PreyFilter).Translate();
            if (ExcludeColonyPrey)
            {
                prey = "Playwright.Compat.RV2.VoreFilter.PreySummary.OutsideColony".Translate(prey);
            }
            string predator = ("Playwright.Compat.RV2.VoreFilter.PredatorSummary." + PredatorFilter).Translate();
            return "Playwright.Compat.RV2.VoreFilter.Summary".Translate(predator, amount, prey, GoalLabel);
        }

        public bool Matches(VoreTrackerRecord record)
        {
            Pawn predator = record.Predator;
            Pawn prey = record.Prey;
            VoreGoalDef goal = record.VoreGoal;
            if (predator == null || prey == null || goal == null)
            {
                return false;
            }

            // RV2 doesn't set IsInterrupted for every early release (surgical removal, debug ejects),
            // so also require the vore to have reached its final stage. A fatal vore with dead prey has done its job either way.
            if (record.IsInterrupted)
            {
                return false;
            }
            if (!record.HasReachedEnd && !(goal.IsLethal && prey.Dead))
            {
                return false;
            }

            if (predator.Faction == null || predator.Faction != Faction.OfPlayerSilentFail)
            {
                return false;
            }
            if (!MatchesPawnFilter(predator, PredatorFilter))
            {
                return false;
            }

            if (ExcludeColonyPrey && prey.Faction != null && prey.Faction == Faction.OfPlayerSilentFail)
            {
                return false;
            }
            if (!MatchesPawnFilter(prey, PreyFilter))
            {
                return false;
            }

            switch (GoalFilter)
            {
                case VoreGoalFilter.AnyFatal:
                    return goal.IsLethal;
                case VoreGoalFilter.AnyNonFatal:
                    return !goal.IsLethal;
                case VoreGoalFilter.Specific:
                    return goal == Goal;
                default:
                    return true;
            }
        }

        private static bool MatchesPawnFilter(Pawn pawn, VorePawnFilter filter)
        {
            switch (filter)
            {
                case VorePawnFilter.Humanlike:
                    return pawn.RaceProps.Humanlike;
                case VorePawnFilter.Animal:
                    return pawn.RaceProps.Animal;
                default:
                    return true;
            }
        }

        public List<FloatMenuOption> GoalOptions()
        {
            var options = new List<FloatMenuOption>();
            foreach (VoreGoalFilter filter in new[] { VoreGoalFilter.Any, VoreGoalFilter.AnyFatal, VoreGoalFilter.AnyNonFatal })
            {
                options.Add(new FloatMenuOption(("Playwright.Compat.RV2.VoreFilter.Goal." + filter).Translate(), () =>
                {
                    GoalFilter = filter;
                    Goal = null;
                }));
            }
            foreach (VoreGoalDef goalDef in DefDatabase<VoreGoalDef>.AllDefs.OrderBy(g => g.label))
            {
                options.Add(new FloatMenuOption(goalDef.LabelCap, () =>
                {
                    GoalFilter = VoreGoalFilter.Specific;
                    Goal = goalDef;
                }));
            }
            return options;
        }

        public List<FloatMenuOption> PredatorOptions()
        {
            return Enum.GetValues(typeof(VorePawnFilter)).Cast<VorePawnFilter>()
                .Select(filter => new FloatMenuOption(("Playwright.Compat.RV2.VoreFilter.Predator." + filter).Translate(), () => PredatorFilter = filter))
                .ToList();
        }

        public List<FloatMenuOption> PreyOptions()
        {
            return Enum.GetValues(typeof(VorePawnFilter)).Cast<VorePawnFilter>()
                .Select(filter => new FloatMenuOption(("Playwright.Compat.RV2.VoreFilter.Prey." + filter).Translate(), () => PreyFilter = filter))
                .ToList();
        }

        public VoreFilter Copy()
        {
            return (VoreFilter)MemberwiseClone();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref GoalFilter, nameof(GoalFilter), VoreGoalFilter.Any);
            Scribe_Defs.Look(ref Goal, nameof(Goal));
            Scribe_Values.Look(ref PredatorFilter, nameof(PredatorFilter), VorePawnFilter.Any);
            Scribe_Values.Look(ref PreyFilter, nameof(PreyFilter), VorePawnFilter.Any);
            Scribe_Values.Look(ref ExcludeColonyPrey, nameof(ExcludeColonyPrey), true);
        }
    }
}
