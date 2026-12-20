using RimWorld;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Rokk.Playwright.UI
{
    /// <summary>
    /// Lets the player pick a scenario to import. Laid out like the game's own scenario selection page:
    /// a list of scenarios on the left, the selected scenario's description and summary on the right.
    /// </summary>
    public class Dialog_ImportScenario : Window
    {
        private const float ScenarioEntryHeight = 68f;
        private const float ListWidthPct = 0.35f;
        private const float ColumnGap = 17f;
        private const float SearchHeight = 30f;
        private const float BottomButtonHeight = 38f;
        private const float BottomButtonWidth = 160f;

        private readonly List<ScenarioImportUtils.ImportableScenario> Scenarios;
        private readonly Action<Scenario> OnImport;

        private ScenarioImportUtils.ImportableScenario Selected;
        private string SearchText = "";
        private Vector2 ListScrollPos = Vector2.zero;
        private Vector2 InfoScrollPos = Vector2.zero;
        private float ListHeight;

        public override Vector2 InitialSize => new Vector2(1020f, 740f);

        /// <param name="onImport">Called with the chosen scenario when the player clicks Import.</param>
        public Dialog_ImportScenario(List<ScenarioImportUtils.ImportableScenario> scenarios, Action<Scenario> onImport) : base()
        {
            Scenarios = scenarios;
            OnImport = onImport;
            Selected = scenarios.FirstOrDefault();
            this.doCloseX = true;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = false;
            this.forcePause = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            // Title
            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, 42f);
            Text.Font = GameFont.Medium;
            Widgets.Label(titleRect, "Playwright.Import.Selector.Title".Translate());
            Text.Font = GameFont.Small;

            Rect mainRect = new Rect(inRect.x, titleRect.yMax, inRect.width, inRect.height - titleRect.height - BottomButtonHeight - 10f);
            Rect listColumn = new Rect(mainRect.x, mainRect.y, mainRect.width * ListWidthPct, mainRect.height).Rounded();
            Rect infoRect = new Rect(listColumn.xMax + ColumnGap, mainRect.y, mainRect.width - listColumn.width - ColumnGap, mainRect.height).Rounded();

            // Search box above the list
            Rect searchRect = new Rect(listColumn.x, listColumn.y, listColumn.width, SearchHeight - 4f);
            SearchText = Widgets.TextField(searchRect, SearchText);
            if (SearchText.NullOrEmpty())
            {
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
                Widgets.Label(new Rect(searchRect.x + 6f, searchRect.y + 2f, searchRect.width - 6f, searchRect.height), "Playwright.Search".Translate());
                GUI.color = Color.white;
            }

            Rect listRect = new Rect(listColumn.x, listColumn.y + SearchHeight, listColumn.width, listColumn.height - SearchHeight);
            DoScenarioList(listRect);

            // Same info panel as the game's scenario selection page: name, description and the full summary
            if (Selected != null)
            {
                ScenarioUI.DrawScenarioInfo(infoRect, Selected.Scenario, ref InfoScrollPos);
            }

            // Bottom buttons
            float buttonY = inRect.yMax - BottomButtonHeight;
            if (Widgets.ButtonText(new Rect(inRect.x, buttonY, BottomButtonWidth, BottomButtonHeight), "Cancel".Translate()))
            {
                Close();
            }
            Rect importRect = new Rect(inRect.xMax - BottomButtonWidth, buttonY, BottomButtonWidth, BottomButtonHeight);
            if (Widgets.ButtonText(importRect, "Playwright.Import".Translate(), active: Selected != null) && Selected != null)
            {
                Scenario scenario = Selected.Scenario;
                Close();
                OnImport(scenario);
            }
        }

        private void DoScenarioList(Rect rect)
        {
            List<ScenarioImportUtils.ImportableScenario> visible = Scenarios.Where(MatchesSearch).ToList();

            Rect viewRect = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(ListHeight, rect.height));
            Widgets.BeginScrollView(rect, ref ListScrollPos, viewRect);
            Listing_Standard listing = new Listing_Standard();
            listing.ColumnWidth = viewRect.width;
            listing.Begin(new Rect(0f, 0f, viewRect.width, 999999f));

            if (visible.Count == 0)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.5f);
                listing.Label("(" + "NoneLower".Translate() + ")");
                GUI.color = Color.white;
            }

            string currentGroup = null;
            foreach (ScenarioImportUtils.ImportableScenario entry in visible)
            {
                if (entry.Group != currentGroup)
                {
                    if (currentGroup != null)
                    {
                        listing.Gap();
                    }
                    Text.Font = GameFont.Small;
                    listing.Label(entry.Group);
                    currentGroup = entry.Group;
                }
                else
                {
                    listing.Gap(6f);
                }

                Rect entryRect = listing.GetRect(ScenarioEntryHeight).ContractedBy(4f);
                DoScenarioEntry(entryRect, entry);
            }

            listing.End();
            ListHeight = listing.CurHeight;
            Widgets.EndScrollView();
        }

        // Mirrors Page_SelectScenario.DoScenarioListEntry: name, with the short description underneath
        private void DoScenarioEntry(Rect rect, ScenarioImportUtils.ImportableScenario entry)
        {
            Scenario scenario = entry.Scenario;
            Widgets.DrawOptionBackground(rect, Selected == entry);
            MouseoverSounds.DoRegion(rect);

            Rect contentRect = rect.ContractedBy(4f);
            Text.Font = GameFont.Small;
            Rect nameRect = contentRect;
            nameRect.height = Text.CalcHeight(entry.Name, nameRect.width);
            Widgets.Label(nameRect, entry.Name);

            Text.Font = GameFont.Tiny;
            Rect summaryRect = contentRect;
            summaryRect.yMin = nameRect.yMax;
            if (!Text.TinyFontSupported)
            {
                summaryRect.yMin -= 6f;
                summaryRect.height += 6f;
            }
            Widgets.Label(summaryRect, scenario.GetSummary());
            Text.Font = GameFont.Small;

            if (Selected != entry && Widgets.ButtonInvisible(rect))
            {
                SoundDefOf.Click.PlayOneShotOnCamera();
                Selected = entry;
                InfoScrollPos = Vector2.zero;
            }
        }

        private bool MatchesSearch(ScenarioImportUtils.ImportableScenario entry)
        {
            if (SearchText.NullOrEmpty())
            {
                return true;
            }
            return entry.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || (entry.Scenario.GetSummary()?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
                || (entry.Group?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false);
        }
    }
}
