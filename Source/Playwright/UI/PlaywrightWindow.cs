using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Factions;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Components.WinConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.Extensions;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using UnityEngine;
using Verse;

namespace Rokk.Playwright.UI
{
    public class PlaywrightWindow : Window
    {
        private PlaywrightStructure PlaywrightStructure = PlaywrightStructure.CreateDefault();
        public Tabs ActiveTab { get; private set; } = Tabs.Intro;
        /// <summary>
        /// Whether the playwright has changed since it was last saved, loaded or reset.
        /// Works by comparing a serialized snapshot of the playwright, so it catches every change
        /// (text fields, component settings, custom ScenParts) without every UI element having to report it.
        /// Serializing is not free, so only check this on demand (closing, resetting), never every frame.
        /// </summary>
        public bool FormDirty
        {
            get
            {
                string snapshot = TakeSnapshot();
                return snapshot.NullOrEmpty() || snapshot != CleanSnapshot;
            }
        }
        private string CleanSnapshot;
        /// <summary>
        /// Used to track whether an error has occurred the last time the player tried to open the Ideoligion Editor.
        /// This usually works in vanilla, but it's necessarily janky due to having to generate a hidden throwaway world.
        /// If true, a small bit of text will be shown informing the player that their current modlist setup may cause it to not work.
        /// </summary>
        public bool IdeoligionEditorHasErrored { get; private set; } = false;

        public bool CanGoToNewColonyScreenAfterwards { get; private set; } = false;

        private int PanelOutlineWidth => 1;
        private Color PanelOutlineColor => Widgets.SeparatorLineColor;
        private Color PanelBGColor => Widgets.MenuSectionBGFillColor;
        private Color PanelSelectionsBGColor => Widgets.WindowBGFillColor;
        private float PanelContentMargin => 5f;

        private float OptionHeight => 50f;
        private float OptionContentMargin => 5f;

        public override Vector2 InitialSize => new Vector2(1200, 800);

        // Auto-listings and scroll positions
        private Vector2 OriginsScrollPos = Vector2.zero;
        private Vector2 OriginContentScrollPos = Vector2.zero;
        private Listing_AutoFitVertical OriginsListing;
        private Listing_AutoFitVertical OriginContentListing;

        private Vector2 AvailableBoonsScrollPosition = Vector2.zero;
        private Listing_AutoFitVertical AvailableBoonsListing;
        private Vector2 SelectedBoonsScrollPosition = Vector2.zero;
        private Listing_AutoFitVertical SelectedBoonsListing;

        private Vector2 AlliesScrollPosition = Vector2.zero;
        private Listing_AutoFitVertical AllyFactionsListing;
        private Vector2 NeutralsScrollPosition = Vector2.zero;
        private Listing_AutoFitVertical NeutralFactionsListing;
        private Vector2 EnemiesScrollPosition = Vector2.zero;
        private Listing_AutoFitVertical EnemyFactionsListing;

        private Vector2 AvailableWinConditionsScrollPos = Vector2.zero;
        private Listing_AutoFitVertical AvailableWinConditionsListing;
        private Vector2 SelectedWinConditionsScrollPos = Vector2.zero;
        private Listing_AutoFitVertical SelectedWinConditionsListing;

        private Vector2 AvailableSpecialConditionsScrollPos = Vector2.zero;
        private Listing_AutoFitVertical AvailableSpecialConditionsListing;
        private Vector2 SelectedSpecialConditionsScrollPos = Vector2.zero;
        private Listing_AutoFitVertical SelectedSpecialConditionsListing;

        private Vector2 CustomScenPartsScrollPos = Vector2.zero;
        private float CustomScenPartsViewHeight = 0f;

        // Dirty hack, this is a dummy scenario used to hold a scenario for the custom scenpart listing
        private Scenario CustomScenPartsHolderScenario = new Scenario();
        private static readonly FieldInfo ScenarioPartsField = AccessTools.Field(typeof(Scenario), "parts");

        private Listing_Standard SummaryListing = new Listing_Standard();
        private Listing_Standard SummaryContentListing = new Listing_Standard();

        private Listing_Standard ReviewListing = new Listing_Standard();
        private Listing_AutoFitVertical ReviewContentListing;
        private Vector2 ReviewContentScrollPos = Vector2.zero;
        private Listing_Standard ReviewErrorListing = new Listing_Standard();

        // Are filled on window open, to ensure components aren't needlessly constructed statically and so their settings can be remembered
        private List<OriginComponent> AvailableOriginComponents;
        private List<BoonComponent> AvailableBoonComponents;
        private List<WinConditionComponent> AvailableWinConditionComponents;
        private List<SpecialConditionComponent> AvailableSpecialConditionComponents;

        /// <param name="canGoToNewColonyScreenAfterwards">
        /// Whether the player should be asked if they want to go to the new colony screen after creating their scenario.
        /// Should be false if you're opening the designer from another window (such as Mod Options). Should probably only be true if opened directly from the main menu landing screen.
        /// </param>
        public PlaywrightWindow(bool canGoToNewColonyScreenAfterwards = false) : base()
        {
            this.closeOnClickedOutside = false;
            this.resizeable = false;
            this.optionalTitle = "Playwright.WindowTitle".Translate();
            this.doCloseX = true;

            this.OriginsListing = new Listing_AutoFitVertical();
            this.OriginContentListing = new Listing_AutoFitVertical();
            this.AvailableBoonsListing = new Listing_AutoFitVertical();
            this.SelectedBoonsListing = new Listing_AutoFitVertical();
            this.AllyFactionsListing = new Listing_AutoFitVertical();
            this.NeutralFactionsListing = new Listing_AutoFitVertical();
            this.EnemyFactionsListing = new Listing_AutoFitVertical();
            this.AvailableWinConditionsListing = new Listing_AutoFitVertical();
            this.SelectedWinConditionsListing = new Listing_AutoFitVertical();
            this.AvailableSpecialConditionsListing = new Listing_AutoFitVertical();
            this.SelectedSpecialConditionsListing = new Listing_AutoFitVertical();
            this.ReviewContentListing = new Listing_AutoFitVertical();

            RefreshAvailableComponents();

            this.CanGoToNewColonyScreenAfterwards = canGoToNewColonyScreenAfterwards;

            MarkClean();
        }

        /// <summary>
        /// (Re)creates every selectable component, so that none of them carry over settings from before.
        /// Selected components are the same instances as the available ones (so their settings are remembered when toggling them off and on),
        /// so this must be done whenever the playwright is reset, or the old settings would come back.
        /// </summary>
        private void RefreshAvailableComponents()
        {
            this.AvailableOriginComponents = OriginComponent.GetAvailableOrigins();
            this.AvailableBoonComponents = BoonComponent.GetAvailableBoons();
            this.AvailableWinConditionComponents = WinConditionComponent.GetAvailableWinConditions();
            this.AvailableSpecialConditionComponents = SpecialConditionComponent.GetAvailableSpecialConditions();
        }

        /// <summary>
        /// Serializes the current playwright to a string. Returns an empty string if that fails.
        /// </summary>
        private string TakeSnapshot()
        {
            if (Scribe.mode != LoadSaveMode.Inactive)
            {
                return string.Empty;
            }

            return Scribe.saver.DebugOutputFor(this.PlaywrightStructure);
        }

        /// <summary>
        /// Marks the current state of the playwright as "no unsaved changes".
        /// </summary>
        private void MarkClean()
        {
            CleanSnapshot = TakeSnapshot();
        }

        public override void DoWindowContents(Rect inRect)
        {
            HookRegistration.CallPlaywrightWindowPreWindowContents(this, PlaywrightStructure, inRect);

            Rect tabPanelRect = new Rect(inRect);
            tabPanelRect.width *= 0.15f;
            tabPanelRect.height *= 0.9f;

            DrawTabPanel(tabPanelRect);

            Rect tabContentRect = new Rect(inRect);
            tabContentRect.width -= tabPanelRect.width + Margin;
            tabContentRect.x += tabPanelRect.width + Margin;
            tabContentRect.height *= 0.9f;

            // Content panel background
            Widgets.DrawBoxSolidWithOutline(tabContentRect, PanelBGColor, PanelOutlineColor, PanelOutlineWidth);
            tabContentRect = PlaywrightDrawHelper.RectWithMargin(tabContentRect, PanelContentMargin);

            switch (ActiveTab)
            {
                case Tabs.Intro:
                    DrawIntroTab(tabContentRect);
                    break;
                case Tabs.Origin:
                    DrawOriginTab(tabContentRect);
                    break;
                case Tabs.Boons:
                    DrawBoonsTab(tabContentRect);
                    break;
                case Tabs.Factions:
                    DrawFactionsTab(tabContentRect);
                    break;
                case Tabs.WinConditions:
                    DrawWinConditionsTab(tabContentRect);
                    break;
                case Tabs.SpecialConditions:
                    DrawSpecialConditionsTab(tabContentRect);
                    break;
                case Tabs.CustomScenParts:
                    DrawCustomScenPartsTab(tabContentRect);
                    break;
                case Tabs.Summary:
                    DrawSummaryTab(tabContentRect);
                    break;
                case Tabs.ReviewAndSave:
                    DrawReviewAndSaveTab(tabContentRect);
                    break;
            }

            Rect buttonBarRect = new Rect(inRect);
            buttonBarRect.height *= 0.1f;
            buttonBarRect.height -= Margin;
            buttonBarRect.y += tabContentRect.height + Margin;
            DrawButtonBar(buttonBarRect);

            HookRegistration.CallPlaywrightWindowPostWindowContents(this, PlaywrightStructure, inRect);
        }

        private void DrawTabPanel(Rect tabPanelRect)
        {
            float currentY = tabPanelRect.y;
            foreach (Tabs value in Enum.GetValues(typeof(Tabs)))
            {
                var buttonRect = new Rect(tabPanelRect);
                buttonRect.height = OptionHeight;
                buttonRect.y = currentY;
                Widgets.DrawOptionBackground(buttonRect, ActiveTab == value);
                if (Widgets.ButtonInvisible(buttonRect))
                {
                    ActiveTab = value;
                    SoundUtils.PlayClick();
                }
                buttonRect = PlaywrightDrawHelper.RectWithMargin(buttonRect, OptionContentMargin);
                Widgets.Label(buttonRect, value.Translate());
                currentY += OptionHeight + (Margin * 0.75f);
            }
        }

        private void DrawIntroTab(Rect contentRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(contentRect);
            listing.Label("Playwright.Tabs.Intro.Welcome".Translate());
            listing.Gap();
            listing.Label("Playwright.Tabs.Intro.Welcome.1".Translate());
            listing.Gap();
            listing.Label("Playwright.Tabs.Intro.Welcome.2".Translate());

            if (ModsConfig.BiotechActive)
            {
                listing.Gap();
                if (listing.ButtonText("Playwright.OpenXenotypeEditor".Translate(), widthPct: 0.2f))
                {
                    PlaywrightUtils.OpenXenotypeEditorWindow();
                }
            }

            if (ModsConfig.IdeologyActive)
            {
                listing.Gap();
                if (listing.ButtonText("Playwright.OpenIdeoligionEditor".Translate(), widthPct: 0.2f))
                {
                    try
                    {
                        PlaywrightUtils.OpenIdeoligionEditor();
                    }
                    catch (Exception ex)
                    {
                        IdeoligionEditorHasErrored = true;
                        throw;
                    }
                }
                if (IdeoligionEditorHasErrored)
                {
                    listing.Gap();
                    GUI.color = Color.yellow;
                    listing.Label("Playwright.ErrorOpeningIdeoligionEditor".Translate());
                    GUI.color = Color.white;
                }
            }

            listing.End();
        }

        private void DrawOriginTab(Rect contentRect)
        {
            List<OriginComponent> origins = this.AvailableOriginComponents;

            Rect welcomeRect = new Rect(contentRect);
            Rect currentWelcomeRect = PlaywrightDrawHelper.NextLabelTranslated(welcomeRect, "Playwright.Tabs.Origin.Welcome");
            currentWelcomeRect.y += Margin * 1.5f;
            currentWelcomeRect.height -= Margin * 1.5f;

            // Left-side rect: render option for each origin
            Rect originList = new Rect(currentWelcomeRect);
            originList.width *= 0.3f;
            originList.width += Margin;
            Rect originListInner = new Rect(originList);
            originListInner.width -= Margin;
            originListInner = OriginsListing.GetScrollViewInnerRect(originListInner);

            Widgets.BeginScrollView(originList, ref OriginsScrollPos, originListInner);
            OriginsListing.Begin(originListInner);

            foreach (OriginComponent origin in origins)
            {
                Rect buttonRect = OriginsListing.GetRect(75f);
                buttonRect = PlaywrightDrawHelper.RectWithMargin(buttonRect, 4f);
                Widgets.DrawOptionBackground(buttonRect, this.PlaywrightStructure.Origin?.Id == origin.Id);
                Rect buttonContentRect = PlaywrightDrawHelper.RectWithMargin(buttonRect, OptionContentMargin);
                Rect tagline = PlaywrightDrawHelper.NextLabel(buttonContentRect, origin.NameTranslated);
                Text.Font = GameFont.Tiny;
                Widgets.Label(tagline, origin.DescriptionShortTranslated);
                Text.Font = GameFont.Small;
                if (Widgets.ButtonInvisible(buttonRect))
                {
                    ConfirmReset(() =>
                    {
                        ChangeOrigin(origin);
                    });
                    SoundUtils.PlayClick();
                }
                OriginsListing.Gap(4f);
            }

            OriginsListing.End();
            Widgets.EndScrollView();

            if (this.PlaywrightStructure.Origin == null)
            {
                return;
            }

            // Right-side rect: render origin description
            Rect originRect = new Rect(currentWelcomeRect);
            originRect.width *= 0.7f;
            originRect.width -= Margin;
            originRect.x += originList.width;
            Widgets.DrawBoxSolidWithOutline(originRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);
            originRect = PlaywrightDrawHelper.RectWithMargin(originRect, Margin);
            originRect.width += Margin * 0.5f;

            DrawSelectedOrigin(originRect);
        }

        private void DrawSelectedOrigin(Rect originRect)
        {
            OriginComponent selectedOrigin = this.PlaywrightStructure.Origin;

            Rect originContentRect = new Rect(originRect);
            originContentRect.width -= Margin;
            originContentRect = OriginContentListing.GetScrollViewInnerRect(originContentRect);

            Widgets.BeginScrollView(originRect, ref OriginContentScrollPos, originContentRect);
            OriginContentListing.Begin(originContentRect);

            selectedOrigin.DoPreContents(OriginContentListing);
            Text.Font = GameFont.Medium;
            OriginContentListing.Label(selectedOrigin.NameTranslated);
            Text.Font = GameFont.Small;
            OriginContentListing.Gap();
            OriginContentListing.Label(selectedOrigin.DescriptionTranslated);
            OriginContentListing.Gap();
            selectedOrigin.DoSettingsContents(OriginContentListing);
            selectedOrigin.DoExtensionsContents(OriginContentListing);
            OriginContentListing.Label(selectedOrigin.SummaryTranslated);

            OriginContentListing.Gap();

            selectedOrigin.DoAdditionalContents(OriginContentListing);

            OriginContentListing.End();

            Widgets.EndScrollView();
        }

        private void ChangeOrigin(OriginComponent origin)
        {
            // Changing origin resets the whole playwright: start every component from scratch, including the newly chosen origin
            RefreshAvailableComponents();
            origin = this.AvailableOriginComponents.FirstOrDefault(o => o.Id == origin.Id) ?? origin;

            this.PlaywrightStructure = PlaywrightStructure.CreateDefault();
            this.PlaywrightStructure.Origin = origin;

            // Set defaults
            this.PlaywrightStructure.Boons.AddRange(origin.DefaultBoons.Union(OriginDefaultsRegistration.GetDefaultBoons(origin.Id).ExecuteFuncs()));
            this.PlaywrightStructure.AllyFactions.AddRange(origin.DefaultAllies.Union(OriginDefaultsRegistration.GetDefaultAllies(origin.Id).ExecuteFuncs()));
            this.PlaywrightStructure.NeutralFactions.AddRange(origin.DefaultNeutrals.Union(OriginDefaultsRegistration.GetDefaultNeutrals(origin.Id).ExecuteFuncs()));
            this.PlaywrightStructure.EnemyFactions.AddRange(origin.DefaultEnemies.Union(OriginDefaultsRegistration.GetDefaultEnemies(origin.Id).ExecuteFuncs()));
            this.PlaywrightStructure.WinConditions.AddRange(origin.DefaultWinConditions.Union(OriginDefaultsRegistration.GetDefaultWinConditions(origin.Id).ExecuteFuncs()));
            this.PlaywrightStructure.SpecialConditions.AddRange(origin.DefaultSpecialConditions.Union(OriginDefaultsRegistration.GetDefaultSpecialConditions(origin.Id).ExecuteFuncs()));

            // Set name, description and summary
            ResetSummaryToOriginDefaults();

            // Call origin changed hook, to let submods remove default components
            HookRegistration.CallPlaywrightOriginChanged(this.PlaywrightStructure, origin);
        }

        private void DrawBoonsTab(Rect contentRect)
        {
            List<BoonComponent> allBoons = this.AvailableBoonComponents;
            List<BoonComponent> selectedBoons = PlaywrightStructure.Boons;
            List<BoonComponent> availableBoons = allBoons.Where(b => b.IsAvailableFor(PlaywrightStructure) && !selectedBoons.Any(sb => sb.Id == b.Id)).ToList();
            Texture2D plusTex = TextureUtils.AddButtonTex;
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;
            Texture2D infoTex = TextureUtils.HelpButtonTex;

            Rect nextRect = PlaywrightDrawHelper.NextLabelTranslated(contentRect, "Playwright.Tabs.Boons.Welcome");
            nextRect.y += Margin;
            nextRect.height -= Margin;
            Widgets.DrawBoxSolidWithOutline(nextRect, PanelBGColor, PanelOutlineColor, PanelOutlineWidth);

            // Available boons
            Rect availableBoonsRect = new Rect(nextRect);
            availableBoonsRect.width *= 0.25f;
            availableBoonsRect.width += Margin;
            availableBoonsRect = PlaywrightDrawHelper.RectWithMargin(availableBoonsRect, PanelContentMargin);
            Rect selectedBoonsRect = new Rect(nextRect);
            selectedBoonsRect.width *= 0.75f;
            selectedBoonsRect.width -= PanelContentMargin;
            selectedBoonsRect.x += availableBoonsRect.width;

            Rect availableBoonsRectInner = PlaywrightDrawHelper.RectWithMargin(availableBoonsRect, PanelContentMargin);
            availableBoonsRectInner.width -= Margin;
            availableBoonsRectInner = AvailableBoonsListing.GetScrollViewInnerRect(availableBoonsRectInner);

            Widgets.BeginScrollView(availableBoonsRect, ref AvailableBoonsScrollPosition, availableBoonsRectInner);
            AvailableBoonsListing.Begin(availableBoonsRectInner);

            foreach (BoonComponent boon in availableBoons)
            {
                Rect boonRect = AvailableBoonsListing.GetRect(OptionHeight);
                Widgets.DrawOptionBackground(boonRect, false);
                Widgets.Label(PlaywrightDrawHelper.RectWithMargin(boonRect, OptionContentMargin), boon.NameTranslated);
                PlaywrightDrawHelper.DrawInTopRight(boonRect, plusTex, 2f, 0.4f);
                if (Widgets.ButtonInvisible(boonRect))
                {
                    selectedBoons.Add(boon);
                    SoundUtils.PlayAdd();
                }
                if (Mouse.IsOver(boonRect))
                {
                    TooltipHandler.TipRegion(boonRect, boon.DescriptionShortTranslated);
                }
            }

            AvailableBoonsListing.End();
            Widgets.EndScrollView();

            // Selected boons
            selectedBoonsRect = PlaywrightDrawHelper.RectWithMargin(selectedBoonsRect, PanelContentMargin);
            Widgets.DrawBoxSolidWithOutline(selectedBoonsRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);
            selectedBoonsRect.x += Margin;
            selectedBoonsRect.width -= Margin;
            Rect selectedBoonsRectInner = new Rect(selectedBoonsRect);
            selectedBoonsRectInner.width -= Margin;
            selectedBoonsRectInner = SelectedBoonsListing.GetScrollViewInnerRect(selectedBoonsRectInner);

            Widgets.BeginScrollView(selectedBoonsRect, ref SelectedBoonsScrollPosition, selectedBoonsRectInner);
            SelectedBoonsListing.Begin(selectedBoonsRectInner);

            foreach (BoonComponent boon in selectedBoons.ToList())
            {
                Rect deleteButtonRect = SelectedBoonsListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                deleteButtonRect = PlaywrightDrawHelper.RectWithMargin(deleteButtonRect, 5f);
                boon.DoBoonContents(SelectedBoonsListing, PlaywrightStructure.Origin);
                boon.DoExtensionsContents(SelectedBoonsListing);
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 2f, 0.4f))
                {
                    selectedBoons.Remove(boon);
                    SoundUtils.PlayRemove();
                }

                if (boon.HasHelp)
                {
                    Rect helpButtonRect = new Rect(deleteButtonRect);
                    helpButtonRect.width -= 32f;
                    if (PlaywrightDrawHelper.DrawButtonInTopRight(helpButtonRect, infoTex, 2f, 0.4f))
                    {
                        Find.WindowStack.Add(new InfoPopupWindow($"Playwright.Components.{boon.Id}.Help".Translate()));
                    }
                }

                Rect lineRect = SelectedBoonsListing.GetRect(PanelOutlineWidth);
                PlaywrightDrawHelper.DrawBottomLine(lineRect, PanelOutlineColor, PanelOutlineWidth);
            }

            SelectedBoonsListing.End();
            Widgets.EndScrollView();
        }

        private void DrawFactionsTab(Rect contentRect)
        {
            // Unfortunately we still have to get these again every frame, because faction components can have duplicates, unlike any other component in Playwright.
            List<FactionComponent> availableFactions = FactionComponent.GetAvailableFactions();
            List<FactionComponent> selectedAllies = PlaywrightStructure.AllyFactions;
            List<FactionComponent> selectedNeutrals = PlaywrightStructure.NeutralFactions;
            List<FactionComponent> selectedEnemies = PlaywrightStructure.EnemyFactions;

            Rect nextRect = PlaywrightDrawHelper.NextLabelTranslated(contentRect, "Playwright.Tabs.Factions.Welcome");
            nextRect.y += Margin;
            nextRect.height -= Margin;

            // RectDivider? I hardly know 'er
            Rect factionHeaderRect = new Rect(nextRect);
            factionHeaderRect.height = 60f;

            Rect alliesHeaderRect = new Rect(factionHeaderRect);
            alliesHeaderRect.width /= 3f;
            Rect neutralsHeaderRect = new Rect(factionHeaderRect);
            neutralsHeaderRect.width /= 3f;
            neutralsHeaderRect.x += alliesHeaderRect.width;
            Rect enemiesHeaderRect = new Rect(factionHeaderRect);
            enemiesHeaderRect.width /= 3f;
            enemiesHeaderRect.x += alliesHeaderRect.width + neutralsHeaderRect.width;
            alliesHeaderRect = PlaywrightDrawHelper.RectWithMargin(alliesHeaderRect, 5f);
            neutralsHeaderRect = PlaywrightDrawHelper.RectWithMargin(neutralsHeaderRect, 5f);
            enemiesHeaderRect = PlaywrightDrawHelper.RectWithMargin(enemiesHeaderRect, 5f);

            alliesHeaderRect = PlaywrightDrawHelper.NextLabelTranslated(alliesHeaderRect, "Playwright.Tabs.Factions.Allies");
            if (Widgets.ButtonText(alliesHeaderRect, "Playwright.Tabs.Factions.AddAlly".Translate()))
            {
                DoFactionFloatMenu(availableFactions, selectedAllies, FactionRelationKind.Ally);
                SoundUtils.PlayClick();
            }


            neutralsHeaderRect = PlaywrightDrawHelper.NextLabelTranslated(neutralsHeaderRect, "Playwright.Tabs.Factions.Neutrals");
            if (Widgets.ButtonText(neutralsHeaderRect, "Playwright.Tabs.Factions.AddNeutral".Translate()))
            {
                DoFactionFloatMenu(availableFactions, selectedNeutrals, FactionRelationKind.Neutral);
                SoundUtils.PlayClick();
            }

            enemiesHeaderRect = PlaywrightDrawHelper.NextLabelTranslated(enemiesHeaderRect, "Playwright.Tabs.Factions.Enemies");
            if (Widgets.ButtonText(enemiesHeaderRect, "Playwright.Tabs.Factions.AddEnemy".Translate()))
            {
                DoFactionFloatMenu(availableFactions, selectedEnemies, FactionRelationKind.Hostile);
                SoundUtils.PlayClick();
            }

            Rect factionContentRect = new Rect(nextRect);
            factionContentRect.y += factionHeaderRect.height;
            factionContentRect.height -= factionHeaderRect.height;
            Widgets.DrawBoxSolidWithOutline(factionContentRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);

            Rect alliesContentRect = new Rect(factionContentRect);
            alliesContentRect.width /= 3f;
            Rect neutralsContentRect = new Rect(factionContentRect);
            neutralsContentRect.width /= 3f;
            neutralsContentRect.x += alliesContentRect.width;
            Rect enemiesContentRect = new Rect(factionContentRect);
            enemiesContentRect.width /= 3f;
            enemiesContentRect.x += alliesContentRect.width + neutralsContentRect.width;

            alliesContentRect = PlaywrightDrawHelper.RectWithMargin(alliesContentRect, PanelContentMargin);
            DrawSelectedFactions(alliesContentRect, AllyFactionsListing, ref AlliesScrollPosition, selectedAllies, FactionRelationKind.Ally);

            neutralsContentRect = PlaywrightDrawHelper.RectWithMargin(neutralsContentRect, PanelContentMargin);
            DrawSelectedFactions(neutralsContentRect, NeutralFactionsListing, ref NeutralsScrollPosition, selectedNeutrals, FactionRelationKind.Neutral);

            enemiesContentRect = PlaywrightDrawHelper.RectWithMargin(enemiesContentRect, PanelContentMargin);
            DrawSelectedFactions(enemiesContentRect, EnemyFactionsListing, ref EnemiesScrollPosition, selectedEnemies, FactionRelationKind.Hostile);

            // Draw divider lines
            // DrawLineVertical is too wide with no way to change it
            float dividerX = factionContentRect.x + (factionContentRect.width / 3f);
            float dividerY1 = factionContentRect.y;
            float dividerY2 = factionContentRect.y + factionContentRect.height;
            Widgets.DrawLine(new Vector2(dividerX, dividerY1), new Vector2(dividerX, dividerY2), Color.white, PanelOutlineWidth);
            dividerX = factionContentRect.x + (factionContentRect.width / 1.5f);
            Widgets.DrawLine(new Vector2(dividerX, dividerY1), new Vector2(dividerX, dividerY2), Color.white, PanelOutlineWidth);
        }

        private void DoFactionFloatMenu(List<FactionComponent> availableFactions, List<FactionComponent> selectedFactions, FactionRelationKind relationKind)
        {
            List<FactionComponent> allSelectedFactions = PlaywrightStructure.AllyFactions
                .Union(PlaywrightStructure.NeutralFactions)
                .Union(PlaywrightStructure.EnemyFactions)
                .ToList();

            var selectableFactions = availableFactions
                .Where(f => f.AllowedDispositions.Contains(relationKind))
                .Where(f => selectedFactions.Count(ef => ef.Id == f.Id) < f.MaxInGroup)
                .Where(f => allSelectedFactions.Count(ef => ef.Id == f.Id) < f.MaxTotal);

            List<FloatMenuOption> floatMenuOptions = new List<FloatMenuOption>();
            foreach (FactionComponent faction in selectableFactions)
            {
                floatMenuOptions.Add(new FloatMenuOption(faction.NameTranslated, () =>
                {
                    // Add a copy: registered faction components are shared instances, and a faction may be added more than once (MaxInGroup)
                    selectedFactions.Add(ScribeUtils.DeepCopy(faction) ?? faction);
                }));
            }
            PlaywrightUtils.OpenFloatMenu(floatMenuOptions);
        }

        private void DrawSelectedFactions(Rect contentRect, Listing_AutoFitVertical factionListing, ref Vector2 scrollPos, List<FactionComponent> selectedFactions, FactionRelationKind relationKind)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            Rect contentInnerRect = new Rect(contentRect);
            contentInnerRect.width -= Margin;
            contentInnerRect = factionListing.GetScrollViewInnerRect(contentInnerRect);

            Widgets.BeginScrollView(contentRect, ref scrollPos, contentInnerRect);
            factionListing.Begin(contentInnerRect);
            foreach (FactionComponent faction in selectedFactions.OrderBy(f => f.SortOrder).ToList())
            {
                Rect deleteButtonRect = factionListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                faction.DoFactionContents(factionListing, relationKind, this.PlaywrightStructure);
                faction.DoExtensionsContents(factionListing);
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0, 0.4f))
                {
                    selectedFactions.Remove(faction);
                    SoundUtils.PlayRemove();
                }
                factionListing.GapLine(10f);
            }
            factionListing.End();
            Widgets.EndScrollView();
        }

        private void DrawWinConditionsTab(Rect contentRect)
        {
            List<WinConditionComponent> allWinConditions = this.AvailableWinConditionComponents;
            List<WinConditionComponent> selectedWinConditions = PlaywrightStructure.WinConditions;
            List<WinConditionComponent> availableWinConditions = allWinConditions.Where(b => b.IsAvailableFor(PlaywrightStructure) && !selectedWinConditions.Any(sb => sb.Id == b.Id)).ToList();
            Texture2D plusTex = TextureUtils.AddButtonTex;
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;
            Texture2D infoTex = TextureUtils.HelpButtonTex;

            Rect nextRect = PlaywrightDrawHelper.NextLabelTranslated(contentRect, "Playwright.Tabs.WinConditions.Welcome");
            nextRect.y += Margin;
            nextRect.height -= Margin;
            Widgets.DrawBoxSolidWithOutline(nextRect, PanelBGColor, PanelOutlineColor, PanelOutlineWidth);

            // Available win conditions
            Rect availableWinConditionsRect = new Rect(nextRect);
            availableWinConditionsRect.width *= 0.25f;
            availableWinConditionsRect.width += Margin;
            availableWinConditionsRect = PlaywrightDrawHelper.RectWithMargin(availableWinConditionsRect, PanelContentMargin);
            Rect selectedWinConditionsRect = new Rect(nextRect);
            selectedWinConditionsRect.width *= 0.75f;
            selectedWinConditionsRect.width -= PanelContentMargin;
            selectedWinConditionsRect.x += availableWinConditionsRect.width;

            Rect availableWinConditionsRectInner = PlaywrightDrawHelper.RectWithMargin(availableWinConditionsRect, PanelContentMargin);
            availableWinConditionsRectInner.width -= Margin;
            availableWinConditionsRectInner = AvailableWinConditionsListing.GetScrollViewInnerRect(availableWinConditionsRectInner);

            Widgets.BeginScrollView(availableWinConditionsRect, ref AvailableWinConditionsScrollPos, availableWinConditionsRectInner);
            AvailableWinConditionsListing.Begin(availableWinConditionsRectInner);

            foreach (WinConditionComponent winCondition in availableWinConditions)
            {
                Rect winConditionRect = AvailableWinConditionsListing.GetRect(OptionHeight);
                Widgets.DrawOptionBackground(winConditionRect, false);
                Widgets.Label(PlaywrightDrawHelper.RectWithMargin(winConditionRect, OptionContentMargin), winCondition.NameTranslated);
                PlaywrightDrawHelper.DrawInTopRight(winConditionRect, plusTex, 2f, 0.4f);
                if (Widgets.ButtonInvisible(winConditionRect))
                {
                    selectedWinConditions.Add(winCondition);
                    SoundUtils.PlayAdd();
                }
                if (Mouse.IsOver(winConditionRect))
                {
                    TooltipHandler.TipRegion(winConditionRect, winCondition.DescriptionShortTranslated);
                }
            }

            AvailableWinConditionsListing.End();
            Widgets.EndScrollView();

            // Selected win conditions
            selectedWinConditionsRect = PlaywrightDrawHelper.RectWithMargin(selectedWinConditionsRect, PanelContentMargin);
            Widgets.DrawBoxSolidWithOutline(selectedWinConditionsRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);
            selectedWinConditionsRect.x += Margin;
            selectedWinConditionsRect.width -= Margin;
            Rect selectedWinConditionsRectInner = new Rect(selectedWinConditionsRect);
            selectedWinConditionsRectInner.width -= Margin;
            selectedWinConditionsRectInner = SelectedWinConditionsListing.GetScrollViewInnerRect(selectedWinConditionsRectInner);

            Widgets.BeginScrollView(selectedWinConditionsRect, ref SelectedWinConditionsScrollPos, selectedWinConditionsRectInner);
            SelectedWinConditionsListing.Begin(selectedWinConditionsRectInner);

            foreach (WinConditionComponent winCondition in selectedWinConditions.ToList())
            {
                Rect deleteButtonRect = SelectedWinConditionsListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                deleteButtonRect = PlaywrightDrawHelper.RectWithMargin(deleteButtonRect, 5f);
                winCondition.DoWinConditionContents(SelectedWinConditionsListing);
                winCondition.DoExtensionsContents(SelectedWinConditionsListing);
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 2f, 0.4f))
                {
                    selectedWinConditions.Remove(winCondition);
                    SoundUtils.PlayRemove();
                }

                if (winCondition.HasHelp)
                {
                    Rect helpButtonRect = new Rect(deleteButtonRect);
                    helpButtonRect.width -= 32f;
                    if (PlaywrightDrawHelper.DrawButtonInTopRight(helpButtonRect, infoTex, 2f, 0.4f))
                    {
                        Find.WindowStack.Add(new InfoPopupWindow($"Playwright.Components.{winCondition.Id}.Help".Translate()));
                    }
                }

                Rect lineRect = SelectedWinConditionsListing.GetRect(PanelOutlineWidth);
                PlaywrightDrawHelper.DrawBottomLine(lineRect, PanelOutlineColor, PanelOutlineWidth);
            }

            SelectedWinConditionsListing.End();
            Widgets.EndScrollView();
        }

        private void DrawSpecialConditionsTab(Rect contentRect)
        {
            List<SpecialConditionComponent> allSpecialConditions = this.AvailableSpecialConditionComponents;
            List<SpecialConditionComponent> selectedSpecialConditions = PlaywrightStructure.SpecialConditions;
            List<SpecialConditionComponent> availableSpecialConditions = allSpecialConditions.Where(b => b.IsAvailableFor(PlaywrightStructure) && !selectedSpecialConditions.Any(sb => sb.Id == b.Id)).ToList();
            Texture2D plusTex = TextureUtils.AddButtonTex;
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;
            Texture2D infoTex = TextureUtils.HelpButtonTex;

            Rect nextRect = PlaywrightDrawHelper.NextLabelTranslated(contentRect, "Playwright.Tabs.SpecialConditions.Welcome");
            nextRect.y += Margin;
            nextRect.height -= Margin;
            Widgets.DrawBoxSolidWithOutline(nextRect, PanelBGColor, PanelOutlineColor, PanelOutlineWidth);

            // Available special conditions
            Rect availableSpecialConditionsRect = new Rect(nextRect);
            availableSpecialConditionsRect.width *= 0.25f;
            availableSpecialConditionsRect.width += Margin;
            availableSpecialConditionsRect = PlaywrightDrawHelper.RectWithMargin(availableSpecialConditionsRect, PanelContentMargin);
            Rect selectedSpecialConditionsRect = new Rect(nextRect);
            selectedSpecialConditionsRect.width *= 0.75f;
            selectedSpecialConditionsRect.width -= PanelContentMargin;
            selectedSpecialConditionsRect.x += availableSpecialConditionsRect.width;

            Rect availableSpecialConditionsRectInner = PlaywrightDrawHelper.RectWithMargin(availableSpecialConditionsRect, PanelContentMargin);
            availableSpecialConditionsRectInner.width -= Margin;
            availableSpecialConditionsRectInner = AvailableSpecialConditionsListing.GetScrollViewInnerRect(availableSpecialConditionsRectInner);

            Widgets.BeginScrollView(availableSpecialConditionsRect, ref AvailableSpecialConditionsScrollPos, availableSpecialConditionsRectInner);
            AvailableSpecialConditionsListing.Begin(availableSpecialConditionsRectInner);

            foreach (SpecialConditionComponent specialCondition in availableSpecialConditions)
            {
                Rect specialConditionRect = AvailableSpecialConditionsListing.GetRect(OptionHeight);
                Widgets.DrawOptionBackground(specialConditionRect, false);
                Widgets.Label(PlaywrightDrawHelper.RectWithMargin(specialConditionRect, OptionContentMargin), specialCondition.NameTranslated);
                PlaywrightDrawHelper.DrawInTopRight(specialConditionRect, plusTex, 2f, 0.4f);
                if (Widgets.ButtonInvisible(specialConditionRect))
                {
                    selectedSpecialConditions.Add(specialCondition);
                    SoundUtils.PlayAdd();
                }
                if (Mouse.IsOver(specialConditionRect))
                {
                    TooltipHandler.TipRegion(specialConditionRect, specialCondition.DescriptionShortTranslated);
                }
            }

            AvailableSpecialConditionsListing.End();
            Widgets.EndScrollView();

            // Selected special conditions
            selectedSpecialConditionsRect = PlaywrightDrawHelper.RectWithMargin(selectedSpecialConditionsRect, PanelContentMargin);
            Widgets.DrawBoxSolidWithOutline(selectedSpecialConditionsRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);
            selectedSpecialConditionsRect.x += Margin;
            selectedSpecialConditionsRect.width -= Margin;
            Rect selectedSpecialConditionsRectInner = new Rect(selectedSpecialConditionsRect);
            selectedSpecialConditionsRectInner.width -= Margin;
            selectedSpecialConditionsRectInner = SelectedSpecialConditionsListing.GetScrollViewInnerRect(selectedSpecialConditionsRectInner);

            Widgets.BeginScrollView(selectedSpecialConditionsRect, ref SelectedSpecialConditionsScrollPos, selectedSpecialConditionsRectInner);
            SelectedSpecialConditionsListing.Begin(selectedSpecialConditionsRectInner);

            foreach (SpecialConditionComponent specialCondition in selectedSpecialConditions.ToList())
            {
                Rect deleteButtonRect = SelectedSpecialConditionsListing.GetRect(0f);
                deleteButtonRect.height = 50f;
                deleteButtonRect = PlaywrightDrawHelper.RectWithMargin(deleteButtonRect, 5f);
                specialCondition.DoSpecialConditionContents(SelectedSpecialConditionsListing);
                specialCondition.DoExtensionsContents(SelectedSpecialConditionsListing);
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 2f, 0.4f))
                {
                    selectedSpecialConditions.Remove(specialCondition);
                    SoundUtils.PlayRemove();
                }

                if (specialCondition.HasHelp)
                {
                    Rect helpButtonRect = new Rect(deleteButtonRect);
                    helpButtonRect.width -= 32f;
                    if (PlaywrightDrawHelper.DrawButtonInTopRight(helpButtonRect, infoTex, 2f, 0.4f))
                    {
                        Find.WindowStack.Add(new InfoPopupWindow($"Playwright.Components.{specialCondition.Id}.Help".Translate()));
                    }
                }

                Rect lineRect = SelectedSpecialConditionsListing.GetRect(PanelOutlineWidth);
                PlaywrightDrawHelper.DrawBottomLine(lineRect, PanelOutlineColor, PanelOutlineWidth);
            }

            SelectedSpecialConditionsListing.End();
            Widgets.EndScrollView();
        }

        private void DrawCustomScenPartsTab(Rect contentRect)
        {
            List<ScenPart> customParts = PlaywrightStructure.CustomScenParts;
            // Everything else that will be in the scenario, so custom parts can be checked against it
            List<ScenPart> generatedParts = GetGeneratedScenParts();

            Rect nextRect = PlaywrightDrawHelper.NextLabelTranslated(contentRect, "Playwright.Tabs.CustomScenParts.Welcome");
            nextRect.y += Margin;
            nextRect.height -= Margin;

            Rect addButtonRect = new Rect(nextRect.x, nextRect.y, 200f, 35f);
            if (Widgets.ButtonText(addButtonRect, "Playwright.Tabs.CustomScenParts.Add".Translate()))
            {
                DoCustomScenPartFloatMenu(generatedParts);
                SoundUtils.PlayClick();
            }

            Rect partsRect = new Rect(nextRect);
            partsRect.y += addButtonRect.height + Margin;
            partsRect.height -= addButtonRect.height + Margin;
            Widgets.DrawBoxSolidWithOutline(partsRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);
            partsRect = PlaywrightDrawHelper.RectWithMargin(partsRect, Margin);

            // Drawn the same way as vanilla's ScenarioUI.DrawScenarioEditInterface, letting ScenPart editors look and behave like they do there
            ScenarioPartsField.SetValue(CustomScenPartsHolderScenario, customParts);
            Rect viewRect = new Rect(0f, 0f, partsRect.width - 16f, CustomScenPartsViewHeight);
            Widgets.BeginScrollView(partsRect, ref CustomScenPartsScrollPos, viewRect);
            Listing_ScenEdit listing = new Listing_ScenEdit(CustomScenPartsHolderScenario);
            listing.ColumnWidth = viewRect.width;
            listing.Begin(new Rect(0f, 0f, viewRect.width, 99999f));

            if (customParts.Count == 0)
            {
                listing.Label("Playwright.Tabs.CustomScenParts.NoneAdded".Translate());
            }

            foreach (ScenPart part in customParts.ToList())
            {
                float partY = listing.CurHeight;
                part.DoEditInterface(listing);
                if (!customParts.Contains(part))
                {
                    continue;
                }

                // Parts that the game doesn't allow removing (usually from an imported scenario) can't be removed here either
                if (!part.def.PlayerAddRemovable)
                {
                    GUI.color = Color.gray;
                    listing.Label("Playwright.CustomScenParts.Locked".Translate());
                    GUI.color = Color.white;
                }

                string conflict = CustomScenPartUtils.GetConflict(part, generatedParts.Concat(customParts));
                if (conflict != null)
                {
                    GUI.color = Color.red;
                    Widgets.DrawBox(new Rect(0f, partY, viewRect.width, listing.CurHeight - partY));
                    listing.Label(conflict);
                    listing.Gap(4f);
                    GUI.color = Color.white;
                }
            }

            listing.End();
            CustomScenPartsViewHeight = listing.CurHeight;
            Widgets.EndScrollView();
        }

        private void DoCustomScenPartFloatMenu(List<ScenPart> generatedParts)
        {
            List<ScenPart> existingParts = generatedParts.Concat(PlaywrightStructure.CustomScenParts).ToList();
            List<FloatMenuOption> floatMenuOptions = CustomScenPartUtils.GetAddableScenPartDefs(existingParts)
                .OrderBy(def => def.label)
                .Select(def => new FloatMenuOption(def.LabelCap, () =>
                {
                    PlaywrightStructure.CustomScenParts.Add(CustomScenPartUtils.MakeCustomScenPart(def, existingParts));
                    SoundUtils.PlayAdd();
                }))
                .ToList();
            PlaywrightUtils.OpenFloatMenu(floatMenuOptions);
        }

        /// <summary>
        /// Get every part that the Playwright generates by itself, without the custom parts.
        /// Returns an empty list if the Playwright can't be built right now.
        /// </summary>
        private List<ScenPart> GetGeneratedScenParts()
        {
            try
            {
                return new PlaywrightBuilder()
                    .MakeScenarioWithoutCustomScenParts(this.PlaywrightStructure, true)
                    .AllParts
                    .ToList();
            }
            catch (PlaywrightBuilderException)
            {
                return new List<ScenPart>();
            }
        }

        private void DrawSummaryTab(Rect contentRect)
        {
            // Summary heading
            Rect summaryIntroRect = new Rect(contentRect);
            summaryIntroRect.height *= 0.1f;
            SummaryListing.Begin(summaryIntroRect);
            SummaryListing.Label("Playwright.Tabs.Summary.Intro".Translate());
            SummaryListing.End();

            Rect summaryRect = new Rect(contentRect);
            summaryRect.height *= 0.9f;
            summaryRect.y += summaryIntroRect.height;
            Widgets.DrawBoxSolidWithOutline(summaryRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);

            Rect summaryContentRect = PlaywrightDrawHelper.RectWithMargin(summaryRect, 10f);
            SummaryContentListing.Begin(summaryContentRect);

            if (SummaryContentListing.ButtonText("Playwright.RandomizeName".Translate(), widthPct: 0.25f))
            {
                SoundUtils.PlayClick();
                this.PlaywrightStructure.Name = NameGenerator.GenerateName(RulePackDefOf.NamerScenario, null, false, null, null, null);
            }

            SummaryContentListing.Label("Playwright.Tabs.Summary.Name".Translate());
            this.PlaywrightStructure.Name = SummaryContentListing.TextEntry(this.PlaywrightStructure.Name, 1);
            SummaryContentListing.Label("Playwright.Tabs.Summary.DescriptionShort".Translate());
            this.PlaywrightStructure.DescriptionShort = SummaryContentListing.TextEntry(this.PlaywrightStructure.DescriptionShort, 1);
            SummaryContentListing.Label("Playwright.Tabs.Summary.Description".Translate());
            this.PlaywrightStructure.Description = SummaryContentListing.TextEntry(this.PlaywrightStructure.Description, 8);
            SummaryContentListing.Label("Playwright.Tabs.Summary.GameStartDialog".Translate());
            this.PlaywrightStructure.GameStartDialogText = SummaryContentListing.TextEntry(this.PlaywrightStructure.GameStartDialogText, 6);

            if (SummaryContentListing.ButtonText("Playwright.Reset".Translate(), widthPct: 0.25f))
            {
                Find.WindowStack.Add(new ConfirmResetSummaryWindow(() =>
                {
                    ResetSummaryToOriginDefaults();
                }));
            }

            SummaryContentListing.End();
        }

        private void DrawReviewAndSaveTab(Rect contentRect)
        {
            // Review heading
            Rect reviewIntroRect = new Rect(contentRect);
            reviewIntroRect.height *= 0.1f;
            ReviewListing.Begin(reviewIntroRect);
            ReviewListing.Label("Playwright.Tabs.ReviewAndSave.Intro".Translate());
            ReviewListing.End();

            Rect reviewRect = new Rect(contentRect);
            reviewRect.height *= 0.9f;
            reviewRect.y += reviewIntroRect.height;
            Widgets.DrawBoxSolidWithOutline(reviewRect, PanelSelectionsBGColor, PanelOutlineColor, PanelOutlineWidth);

            Rect reviewContentRect = PlaywrightDrawHelper.RectWithMargin(reviewRect, 10f);

            PlaywrightBuilder builder = new PlaywrightBuilder();
            Scenario previewScenario = null;
            string errorText = null;
            bool hasError = false;
            try
            {
                previewScenario = builder.MakeScenario(this.PlaywrightStructure, true);
            }
            catch (PlaywrightBuilderException ex)
            {
                hasError = true;
                errorText = ex.Message;
            }
            catch (Exception ex)
            {
                Log.Error("[Playwright] An error occurred while previewing the generated scenario:");
                Log.Error(ex.Message);
                Log.Error(ex.StackTrace);
                // Have to draw this here if we want to rethrow the exception (and we DO want to rethrow it!)
                // Since we rethrow, we don't have to set errorText, we just bail
                ReviewErrorListing.Begin(reviewContentRect);
                GUI.color = Color.yellow;
                ReviewErrorListing.Label("Playwright.Tabs.ReviewAndSave.ErrorUnknownException".Translate());
                ReviewErrorListing.Gap();
                GUI.color = Color.red;
                ReviewErrorListing.Label(ex.Message);
                ReviewErrorListing.Label(ex.StackTrace);
                GUI.color = Color.white;
                ReviewErrorListing.End();
                throw;
            }

            if (hasError)
            {
                GUI.color = Color.yellow;
                ReviewErrorListing.Begin(reviewContentRect);
                ReviewErrorListing.Label("Playwright.Tabs.ReviewAndSave.ErrorBuilderException".Translate());
                ReviewErrorListing.Gap();
                ReviewErrorListing.Label(errorText);
                ReviewErrorListing.End();
                GUI.color = Color.white;
                return;
            }

            // If we got this far, we have a working scenario
            Rect reviewContentRectInner = new Rect(reviewContentRect);
            reviewContentRectInner.width -= Margin;
            reviewContentRectInner = ReviewContentListing.GetScrollViewInnerRect(reviewContentRectInner);
            Widgets.BeginScrollView(reviewContentRect, ref ReviewContentScrollPos, reviewContentRectInner);
            ReviewContentListing.Begin(reviewContentRectInner);

            Text.Font = GameFont.Medium;
            ReviewContentListing.Label(previewScenario.name);
            Text.Font = GameFont.Small;

            ReviewContentListing.Label(previewScenario.GetFullInformationText());

            ReviewContentListing.End();
            Widgets.EndScrollView();
        }

        private void DrawButtonBar(Rect contentRect)
        {
            const float ButtonHeight = 38f;
            const float ButtonWidth = 140f;
            const float ButtonMargin = 8f;

            float buttonY = contentRect.yMax - ButtonHeight - ButtonMargin;
            float leftX = contentRect.x;

            Rect saveRect = new Rect(leftX, buttonY, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(saveRect, "Save".Translate()))
            {
                // Only counts as saved once the file was actually written, not if the player cancels the save dialog
                Find.WindowStack.Add(new Dialog_PlaywrightList_Save(this.PlaywrightStructure, MarkClean));
            }

            Rect loadRect = new Rect(saveRect.xMax + ButtonMargin, buttonY, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(loadRect, "Load".Translate()))
            {
                Find.WindowStack.Add(new Dialog_PlaywrightList_Load((PlaywrightStructure loadedStructure) =>
                {
                    this.PlaywrightStructure = loadedStructure;
                    MarkClean();
                }));
            }

            Rect importRect = new Rect(loadRect.xMax + ButtonMargin, buttonY, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(importRect, "Playwright.Import".Translate()))
            {
                OpenImportSelector();
            }
            TooltipHandler.TipRegion(importRect, "Playwright.Import.Tooltip".Translate());

            // Always shown, but only usable on the Review & Save tab, where the player can see what they're about to create
            Rect generateRect = new Rect(contentRect.xMax - ButtonWidth - ButtonMargin, buttonY, ButtonWidth, ButtonHeight);
            bool canCreate = ActiveTab == Tabs.ReviewAndSave;
            if (canCreate)
            {
                if (Widgets.ButtonText(generateRect, "Playwright.CreateScenario".Translate()))
                {
                    this.CompileScenario();
                }
            }
            else
            {
                PlaywrightDrawHelper.DrawDisabledButton(generateRect, "Playwright.CreateScenario".Translate());
                TooltipHandler.TipRegion(generateRect, "Playwright.CreateScenario.WrongTab".Translate("Playwright.Tabs.ReviewAndSave".Translate()));
            }
        }

        /// <summary>
        /// Lets the player pick a scenario to import, replacing the current playwright with it.
        /// </summary>
        private void OpenImportSelector()
        {
            List<ScenarioImportUtils.ImportableScenario> scenarios = ScenarioImportUtils.GetImportableScenarios();
            if (scenarios.Count == 0)
            {
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.Import.NoScenarios".Translate()));
                return;
            }

            SoundUtils.PlayClick();
            Find.WindowStack.Add(new Dialog_ImportScenario(scenarios, ImportScenario));
        }

        /// <summary>
        /// Imports a scenario, and (after asking to discard unsaved changes) replaces the current playwright with it.
        /// If the import fails, the current playwright is left untouched.
        /// </summary>
        private void ImportScenario(Scenario scenario)
        {
            ScenarioImportResult result;
            try
            {
                result = new ScenarioImporter().Import(scenario);
            }
            catch (Exception ex)
            {
                Log.Error($"[Playwright] Error importing scenario {scenario?.name}: {ex}");
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.Import.Failed".Translate()));
                return;
            }

            ConfirmReset(() =>
            {
                // Start every component from scratch, like when changing the origin
                RefreshAvailableComponents();
                // The "origin changed" hooks are intentionally not called: they add an origin's default components,
                // but an imported playwright should only have what the scenario has. Addons use the scenario imported hook instead.
                this.PlaywrightStructure = result.Structure;
                // On the Intro tab nothing visibly changes after an import, so show the result
                if (ActiveTab == Tabs.Intro)
                {
                    ActiveTab = Tabs.ReviewAndSave;
                }
                Find.WindowStack.Add(new ScenarioImportReportWindow(result));
            });
        }

        private void ResetSummaryToOriginDefaults()
        {
            // Import origin should take from the selected scenario
            if (this.PlaywrightStructure.Origin?.Id == ImportOrigin.ComponentId)
            {
                var basedOnScenario = this.PlaywrightStructure.Origin.BasedOnScenario;
                if (basedOnScenario?.scenario == null)
                {
                    return;
                }
                this.PlaywrightStructure.Name = basedOnScenario.scenario.name;
                this.PlaywrightStructure.DescriptionShort = basedOnScenario.scenario.summary;
                this.PlaywrightStructure.Description = basedOnScenario.scenario.description;
            }
            else
            {
                this.PlaywrightStructure.Name = this.PlaywrightStructure.Origin?.NameTranslated;
                this.PlaywrightStructure.DescriptionShort = this.PlaywrightStructure.Origin?.DescriptionShortTranslated;
                this.PlaywrightStructure.Description = this.PlaywrightStructure.Origin?.DescriptionTranslated;
            }
        }

        private void CompileScenario()
        {
            PlaywrightBuilder builder = new PlaywrightBuilder();
            try
            {
                Scenario scenario = builder.MakeScenario(this.PlaywrightStructure, false);
                Find.WindowStack.Add(new Dialog_ScenarioList_Save(scenario, () =>
                {
                    MarkClean();
                    if (!CanGoToNewColonyScreenAfterwards)
                    {
                        return;
                    }

                    Find.WindowStack.Add(new ScenarioSavedPopupWindow((bool shouldGoToNewGame) =>
                    {
                        if (shouldGoToNewGame)
                        {
                            // Call base close class to bypass our FormDirty checks
                            base.Close(true);
                            Find.WindowStack.Add(new Page_SelectScenario());
                            // I have attempted to pre-select the scenario that was just saved,
                            // but no matter what I do, I can't get the selection to work properly.
                            // It seems to pre-select a stale copy of the just saved scenario instead, even if I first reload the scenario from the lister,
                            // and even if the lister is marked dirty. I give up, it's not worth the potential breakage for a slight convenience feature.
                            // (Sorry!)
                        }
                    }));
                }));
            }
            catch (PlaywrightBuilderException ex)
            {
                Log.Warning("[Playwright] Builder error while generating scenario: " + ex.Message);
                Log.Warning(ex.StackTrace);
                Find.WindowStack.Add(new InfoPopupWindow(ex.Message));
            }
            catch (Exception ex)
            {
                Log.Error("[Playwright] Error generating scenario: " + ex.Message);
                Log.Error(ex.StackTrace);
                Find.WindowStack.Add(new InfoPopupWindow("Playwright.ErrorSavingScenario".Translate()));
                throw;
            }
        }

        /// <summary>
        /// Runs <paramref name="onConfirmed"/>, but asks with a confirm reset popup first if the form is dirty.
        /// Also sets <see cref="FormDirty"/> back to false if reset was confirmed.
        /// Used to ask the user if they want to discard their unsaved changes before doing something.
        /// </summary>
        public void ConfirmReset(Action onConfirmed)
        {
            if (!FormDirty)
            {
                // Nothing was lost, so the new state (e.g. a freshly selected origin) counts as unchanged too
                onConfirmed();
                MarkClean();
                return;
            }

            Find.WindowStack.Add(new ConfirmResetWindow(() =>
            {
                onConfirmed();
                MarkClean();
            }));
        }

        /// <summary>
        /// Recalculate the height of all AutoFit listings in the UI.
        /// This could be when the playwright structure is changed externally (such as when a saved playwright is loaded, or the origin is changed).
        /// Could also be if a component has requested it. Normally only the component's listing should have to be recalculated,
        /// but changing a component also tends to affect the scenario summary text, so now that has to be recalculated too.
        /// These recalculations happen quite often but it's not a major issue, as it only happens on user interaction and is fairly cheap.
        /// </summary>
        [Obsolete("Invalidation logic is no longer used, listings now re-measure automatically. Will be removed in RimWorld 1.7.")]
        public void InvalidateAutoListings()
        {

        }

        public override void Close(bool doCloseSound = true)
        {
            if (!FormDirty)
            {
                base.Close(doCloseSound);
                return;
            }

            Find.WindowStack.Add(new ConfirmCloseWindow(() =>
            {
                base.Close(doCloseSound);
            }));
        }

        public override void OnAcceptKeyPressed()
        {
            // This window can have multiline text input fields, we should do absolutely nothing on enter press
        }

        public override void OnCancelKeyPressed()
        {
            // Will ask the player to save first
            this.Close(true);
        }

        public enum Tabs
        {
            Intro,
            Origin,
            Boons,
            Factions,
            WinConditions,
            SpecialConditions,
            CustomScenParts,
            Summary,
            ReviewAndSave
        }
    }
}
