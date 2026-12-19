using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    /// <summary>
    /// Base class for scenario parts that add win conditions.
    /// </summary>
    public abstract class ScenPart_WinCondition : ScenPart
    {
        /// <summary>
        /// Whether the player has won, for *this specific* ScenPart.
        /// A ScenPart_WinCondition can only award a win once, per part.
        /// </summary>
        public bool Won;

        // Used to make "fade out and then win" work
        private float FadeEndTime;
        private Action CountdownEnded;

        // Summarize all win conditions under 1 summary heading
        public string SummaryTag => "Playwright_WinCondition";
        public override string Summary(Scenario scen)
        {
            return ScenSummaryList.SummaryWithList(scen, SummaryTag, "Playwright.ScenParts.WinCondition.SummaryIntro".Translate());
        }
        public abstract override IEnumerable<string> GetSummaryListEntries(string tag);

        /// <summary>
        /// Whether this part is currently being played ingame.
        /// </summary>
        /// <remarks>
        /// Example: true if ingame and clicking "Review Scenario", false if in the menu and just making a scenario.
        /// </remarks>
        /// This is used to display win condition progress.
        protected bool IsInCurrentGame => Current.ProgramState == ProgramState.Playing && Find.Scenario?.AllParts.Contains(this) == true;

        /// <summary>
        /// All alive pawns of the player faction that count as permanent members of the colony:
        /// excludes temporary quest lodgers and pawns in cryptosleep. Still includes animals and mechs, callers filter those as needed.
        /// </summary>
        protected static IEnumerable<Pawn> PermanentPlayerPawns => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction_NoCryptosleep
            .Where(p => !p.IsQuestLodger());

        /// <summary>
        /// Text describing how far along the player is with this win condition, like "(12/30)".
        /// Guaranteed to only be called while <see cref="IsInCurrentGame"/> is true and the player hasn't won this part yet.
        /// </summary>
        /// <remarks>
        /// Can be null if progress doesn't apply for this win condition.
        /// </remarks>
        protected virtual string GetProgressText()
        {
            return null;
        }

        /// <summary>
        /// Formats the progress towards a target amount, like "(12/30)", for use in <see cref="GetProgressText"/>.
        /// </summary>
        protected static string FormatProgress(int current, int target)
        {
            return "Playwright.ScenParts.WinCondition.Progress".Translate(current, target);
        }

        /// <summary>
        /// Appends the progress (or "achieved") to a summary entry while ingame.
        /// Returns just the summary entry instead if in the menu.
        /// </summary>
        protected string WithProgress(string summaryEntry)
        {
            if (!IsInCurrentGame)
            {
                return summaryEntry;
            }

            if (Won)
            {
                return summaryEntry + " " + "Playwright.ScenParts.WinCondition.Achieved".Translate();
            }

            string progress = GetProgressText();
            if (string.IsNullOrEmpty(progress))
            {
                return summaryEntry;
            }
            return summaryEntry + " " + progress;
        }

        protected abstract void DoHelpButton();

        public override void Tick()
        {
            if (CountdownEnded == null)
            {
                return;
            }

            if (Time.realtimeSinceStartup >= FadeEndTime)
            {
                CountdownEnded();
                CountdownEnded = null;
            }
        }

        /// <summary>
        /// Fades the screen to white over 5 seconds and then runs <seealso cref="WinGame"/>. Recommended way to trigger a win.
        /// </summary>
        /// <param name="winIntroKey">Translation key to use for the win screen intro. Example text: "You've launched the ship!"</param>
        /// <param name="winEndingKey">Translation key to use for the win screen outro, before the credits. Example text: "Your machine persona will now try to guide the ship..."</param>
        /// <param name="winColonistsKey">Translation key to use for the summary heading of the spotlight colonists. Example text: "These colonists escaped:"</param>
        /// <param name="spotlightPawns">List of pawns to put in the spotlight, listing their names in the win screen under the <paramref name="winColonistsKey"/> text. If null, defaults to all alive colonists.</param>
        /// <param name="showLeftBehindPawns">If true, any alive colonists not in <paramref name="spotlightPawns"/> are shown as "These colonists were left behind:". If false, they are not shown in the credits at all.</param>
        /// <param name="creditsSong">The credits song to play. If null, defaults to <see cref="SongDefOf.EndCreditsSong"/>.</param>
        /// <param name="fadeColor">The color to fade out to. If null, defaults to <see cref="Color.white"/>.</param>
        /// <param name="fadeDuration">How long the fade out should last. Defaults to 5f (5 seconds).</param>
        protected virtual void FadeOutAndWinGame(string winIntroKey, string winEndingKey, string winColonistsKey, List<Pawn> spotlightPawns = null, bool showLeftBehindPawns = false, SongDef creditsSong = null, Color? fadeColor = null, float fadeDuration = 5f)
        {
            if (fadeColor == null)
            {
                fadeColor = Color.white;
            }

            Won = true;
            FadeEndTime = Time.realtimeSinceStartup + fadeDuration;
            CountdownEnded = () =>
            {
                WinGame(winIntroKey, winEndingKey, winColonistsKey, spotlightPawns, showLeftBehindPawns, creditsSong);
            };
            ScreenFader.StartFade(fadeColor.Value, fadeDuration);
        }

        /// <summary>
        /// Immediately wins the game. Not recommended to use directly, use <seealso cref="FadeOutAndWinGame"/> instead to avoid jumpscaring players.
        /// </summary>
        /// <param name="winIntroKey">Translation key to use for the win screen intro. Example text: "You've launched the ship!"</param>
        /// <param name="winEndingKey">Translation key to use for the win screen outro, before the credits. Example text: "Your machine persona will now try to guide the ship..."</param>
        /// <param name="winColonistsKey">Translation key to use for the summary heading of the spotlight colonists. Example text: "These colonists escaped:"</param>
        /// <param name="spotlightPawns">List of pawns to put in the spotlight, listing their names in the win screen under the <paramref name="winColonistsKey"/> text. If null, defaults to all alive colonists.</param>
        /// <param name="showLeftBehindPawns">If true, any alive colonists not in <paramref name="spotlightPawns"/> are shown as "These colonists were left behind:". If false, they are not shown in the credits at all.</param>
        /// <param name="creditsSong">The credits song to play. If null, defaults to <see cref="SongDefOf.EndCreditsSong"/>.</param>
        protected virtual void WinGame(string winIntroKey, string winEndingKey, string winColonistsKey, List<Pawn> spotlightPawns = null, bool showLeftBehindPawns = false, SongDef creditsSong = null)
        {
            Won = true;
            if (creditsSong == null)
            {
                creditsSong = SongDefOf.EndCreditsSong;
            }

            if (spotlightPawns == null)
            {
                spotlightPawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction;
            }

            List<Pawn> pawns;
            if (showLeftBehindPawns)
            {
                pawns = spotlightPawns;
            }
            else
            {
                pawns = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction;
            }

            StringBuilder spotlightBuilder = new StringBuilder();
            foreach (Pawn spotlightPawn in spotlightPawns)
            {
                spotlightBuilder.AppendLine(spotlightPawn.LabelCap);
            }

            string credits = GameVictoryUtility.MakeEndCredits(
                winIntroKey.Translate(),
                winEndingKey.Translate(),
                spotlightBuilder.ToString(),
                winColonistsKey, pawns);
            GameVictoryUtility.ShowCredits(credits, creditsSong, false, 5f);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Won, nameof(Won), false);
        }
    }
}
