using RimWorld;
using Rokk.Playwright.UI;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public class WinCondition_Colony : ScenPart_WinCondition
    {
        public int Colonists = 30;
        private string ColonistsBuffer = "30";

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            // Initialize the draw helper for scenpart editors.
            // The "3" here is the number of rows that the editor should have.
            // helper.NextRect() gets a rect for the next row.
            // helper.Skip(1) leaves a 1-row gap.
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * 3);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, 3);

            Widgets.IntEntry(helper.NextRect(), ref Colonists, ref ColonistsBuffer);
            if (Colonists < 1)
            {
                Colonists = 1;
                ColonistsBuffer = "1";
            }

            helper.Skip(1);

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag)
            {
                yield return WithProgress("Playwright.ScenParts.WinCondition_Colony.Summary".Translate(Colonists));
            }
        }

        protected override string GetProgressText()
        {
            return FormatProgress(CountColonists(), Colonists);
        }

        private int CountColonists()
        {
            return PermanentPlayerPawns
                .Count(p => !p.IsAnimal && !p.IsColonyMech);
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.WinCondition_Colony.Help".Translate()));
        }

        public override void Tick()
        {
            // Always run base.Tick(). This handles the fade to white countdown, and showing the credits once the fade is done.
            // You can skip running this if you want to use your own fade logic, or if you call WinGame() directly without fade.
            base.Tick();
            if (Won)
            {
                return;
            }

            // Winning is kind of rare (tends to only happen once per run after all).
            // When making a Win Condition, limit how often it runs. This one runs once every 3000 ticks.
            // Try to stagger the numbers so you're not "doing nothing" most of the time,
            // and then suddenly checking a whole bunch of win conditions all on the same tick.
            // If your win condition checks are even slightly laggy, this would result in noticeable lagspikes.
            if (Find.TickManager.TicksGame % 3000 == 0)
            {
                if (CountColonists() >= Colonists)
                {
                    FadeOutAndWinGame(
                        "Playwright.ScenParts.WinCondition_Colony.WinIntro",
                        "Playwright.ScenParts.WinCondition_Colony.WinEnding",
                        "Playwright.ScenParts.WinCondition_Colony.WinColonists"
                    );
                }
            }
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// (Progress towards a win condition is not a setting and is left out.)
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombineInt(hash, Colonists);
            return hash;
        }

        public override void ExposeData()
        {
            // Always run base.ExposeData()! This handles saving the "Won" flag.
            base.ExposeData();
            Scribe_Values.Look(ref Colonists, nameof(Colonists));
            ColonistsBuffer = Colonists.ToString();
        }
    }
}
