using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.ScenParts
{
    public class WinCondition_Conquest : ScenPart_WinCondition
    {
        public bool AllowAllies = true;
        public bool IgnoreOrbitalSettlements = false;

        public override void DoEditInterface(Listing_ScenEdit listing)
        {
            // The orbital settlements checkbox only does something if there are any space layers (like Odyssey's orbit)
            bool showOrbitalCheckbox = PlaywrightUtils.AnySpaceLayersExist();
            int rows = showOrbitalCheckbox ? 4 : 3;
            var scenPartRect = listing.GetScenPartRect(this, RowHeight * rows);
            var helper = new ScenPartDrawHelper(scenPartRect, RowHeight, rows);

            helper.Skip(1);

            Widgets.CheckboxLabeled(helper.NextRect(), "Playwright.ScenParts.WinCondition_Conquest.AllowAllies".Translate(), ref AllowAllies);
            if (showOrbitalCheckbox)
            {
                Widgets.CheckboxLabeled(helper.NextRect(), "Playwright.ScenParts.WinCondition_Conquest.IgnoreOrbitalSettlements".Translate(), ref IgnoreOrbitalSettlements);
            }
            else
            {
                IgnoreOrbitalSettlements = false;
            }

            if (Widgets.ButtonText(helper.NextRect(), "?"))
            {
                DoHelpButton();
            }
        }

        public override IEnumerable<string> GetSummaryListEntries(string tag)
        {
            if (tag == SummaryTag)
            {
                if (AllowAllies)
                {
                    yield return WithProgress("Playwright.ScenParts.WinCondition_Conquest.Summary".Translate());
                }
                else
                {
                    yield return WithProgress("Playwright.ScenParts.WinCondition_Conquest.SummaryNoAllies".Translate());
                }
            }
        }

        protected override string GetProgressText()
        {
            return "Playwright.ScenParts.WinCondition_Conquest.Progress".Translate(GetRemainingSettlements().Count());
        }

        private IEnumerable<Settlement> GetRemainingSettlements()
        {
            var settlements = Find.WorldObjects.Settlements
                .Where(s => s.Faction != null && !s.Faction.IsPlayer);

            if (AllowAllies)
            {
                settlements = settlements.Where(s => s.Faction.PlayerRelationKind != FactionRelationKind.Ally);
            }

            if (IgnoreOrbitalSettlements)
            {
                // Settlements on space layers, such as the orbital stations from Odyssey
                settlements = settlements.Where(s => s.Tile.LayerDef?.isSpace != true);
            }

            return settlements;
        }

        public override void Tick()
        {
            base.Tick();
            if (Won)
            {
                return;
            }

            if (Find.TickManager.TicksGame % 3100 == 0)
            {
                if (!GetRemainingSettlements().Any())
                {
                    // Check if we should show the "you and your alliance" credits text, or just "you"
                    bool playerHasAllies = false;
                    if (AllowAllies)
                    {
                        FieldInfo relationsFieldInfo = AccessTools.Field(typeof(Faction), "relations");
                        var playerRelations = (List<FactionRelation>)relationsFieldInfo.GetValue(Faction.OfPlayer);
                        playerHasAllies = playerRelations.Any(r => r.kind == FactionRelationKind.Ally);
                    }
                    string winIntroKey = "Playwright.ScenParts.WinCondition_Conquest.WinIntro";
                    if (!playerHasAllies)
                    {
                        winIntroKey = "Playwright.ScenParts.WinCondition_Conquest.WinIntroNoAllies";
                    }

                    FadeOutAndWinGame(
                        winIntroKey,
                        "Playwright.ScenParts.WinCondition_Conquest.WinEnding",
                        "Playwright.ScenParts.WinCondition_Conquest.WinColonists"
                    );
                }
            }
        }

        protected override void DoHelpButton()
        {
            Find.WindowStack.Add(new InfoPopupWindow("Playwright.ScenParts.WinCondition_Conquest.Help".Translate()));
        }

        /// <summary>
        /// Covers every setting of this part, so that the scenario editor notices when it is changed.
        /// (Progress towards a win condition is not a setting and is left out.)
        /// </summary>
        public override int GetHashCode()
        {
            int hash = base.GetHashCode();
            hash = Gen.HashCombineStruct(hash, AllowAllies);
            hash = Gen.HashCombineStruct(hash, IgnoreOrbitalSettlements);
            return hash;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref AllowAllies, nameof(AllowAllies), true);
            Scribe_Values.Look(ref IgnoreOrbitalSettlements, nameof(IgnoreOrbitalSettlements), false);
        }
    }
}
