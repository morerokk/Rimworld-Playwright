using HarmonyLib;
using RimVore2;
using RimWorld;
using Rokk.Playwright.Compat.RV2.ScenParts;
using Rokk.Playwright.Components.SpecialConditions;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.Extensions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.RV2.Components.SpecialConditions
{
    public class ForcedDesignationsSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_RV2_ForcedDesignations";
        public override bool HasHelp => true;

        public List<DesignationEntry> Designations = new List<DesignationEntry>();

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.Compat_RV2_ForcedDesignations.Add".Translate()))
            {
                Designations.Add(new DesignationEntry());
                SoundUtils.PlayAdd();
            }

            DoDesignationsContents(specialConditionContentListing);
        }

        private void DoDesignationsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            float oldWidth = specialConditionContentListing.ColumnWidth;
            specialConditionContentListing.ColumnWidth *= 0.9f;

            foreach (DesignationEntry entry in Designations.ToList())
            {
                specialConditionContentListing.GapLine();
                // Draw buttons (select designation), (on/off), (select pawn generation context)
                Rect rowRect = specialConditionContentListing.GetRect(35f);

                Rect designationButtonRect = new Rect(rowRect);
                designationButtonRect.width *= 0.3f;
                if (Widgets.ButtonText(designationButtonRect, entry.DesignationLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (RV2DesignationDef designationDef in DesignationUtils.GetSelectableDesignations())
                    {
                        options.Add(new FloatMenuOption(DesignationUtils.GetDesignationLabel(designationDef), () =>
                        {
                            entry.Designation = designationDef;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                if (entry.Designation != null && !entry.Designation.description.NullOrEmpty())
                {
                    TooltipHandler.TipRegion(designationButtonRect, entry.Designation.description);
                }

                Rect stateButtonRect = new Rect(rowRect);
                stateButtonRect.width *= 0.2f;
                stateButtonRect.x += designationButtonRect.width;
                if (Widgets.ButtonText(stateButtonRect, DesignationUtils.GetStateLabel(entry.Enabled)))
                {
                    entry.Enabled = !entry.Enabled;
                    SoundUtils.PlayClick();
                }

                Rect contextButtonRect = new Rect(rowRect);
                contextButtonRect.width *= 0.3f;
                contextButtonRect.x += designationButtonRect.width + stateButtonRect.width;
                if (Widgets.ButtonText(contextButtonRect, entry.ContextLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (PawnGenerationContext context in Enum.GetValues(typeof(PawnGenerationContext)))
                    {
                        options.Add(new FloatMenuOption(context.Translate(), () =>
                        {
                            entry.Context = context;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }

                Rect deleteButtonRect = new Rect(rowRect);
                deleteButtonRect.width *= 0.2f;
                deleteButtonRect.x += designationButtonRect.width + stateButtonRect.width + contextButtonRect.width;
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Designations.Remove(entry);
                    SoundUtils.PlayRemove();
                }

                // Warn about entries that would contradict each other
                if (GetConflictingEntry(entry) != null)
                {
                    GUI.color = Color.red;
                    specialConditionContentListing.Label("Playwright.Components.SpecialConditions.Compat_RV2_ForcedDesignations.ConflictWarning".Translate());
                    GUI.color = Color.white;
                }

                // Finally, draw a chance slider on a new line
                entry.Chance = specialConditionContentListing.SliderLabeled("Playwright.ChancePercentage".Translate(entry.Chance * 100f), entry.Chance, 0f, 1f, 0.25f, "Playwright.Components.SpecialConditions.Compat_RV2_ForcedDesignations.Chance.Help".Translate());
                entry.Chance = MathF.Round(entry.Chance, 2);
            }

            specialConditionContentListing.ColumnWidth = oldWidth;
        }

        /// <summary>
        /// Another entry for the same designation that applies to some of the same pawns, or null if there is none.
        /// The generated scenario parts for such entries would contradict each other, and which one wins would depend on their order.
        /// </summary>
        private DesignationEntry GetConflictingEntry(DesignationEntry entry)
        {
            if (entry.Designation == null)
            {
                return null;
            }

            return Designations.FirstOrDefault(other => other != entry && other.Designation == entry.Designation && other.Context.OverlapsWith(entry.Context));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (var conflictCheckEntry in Designations)
            {
                var conflictingEntry = GetConflictingEntry(conflictCheckEntry);
                if (conflictingEntry != null)
                {
                    throw new PlaywrightBuilderException("Playwright.Components.SpecialConditions.Compat_RV2_ForcedDesignations.Conflict".Translate(DesignationUtils.GetDesignationLabel(conflictCheckEntry.Designation), conflictCheckEntry.Context.Translate(), conflictingEntry.Context.Translate()));
                }
            }

            foreach (var entry in Designations)
            {
                if (entry.Designation == null)
                {
                    continue;
                }
                scenarioParts.Add(ForcedDesignation.MakeForcedDesignationPart(entry.Designation, entry.Enabled, entry.Context, entry.Chance));
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            var contextInfo = AccessTools.Field(typeof(ScenPart_PawnModifier), "context");
            var chanceInfo = AccessTools.Field(typeof(ScenPart_PawnModifier), "chance");
            return context.TryClaimEntries(this, Designations, context.RemainingOfDef<ForcedDesignation>(DefOfs.ScenPartDefOf.Playwright_RV2_ForcedDesignation), part =>
                part.Designation == null ? null : new DesignationEntry()
                {
                    Designation = part.Designation,
                    Enabled = part.Enabled,
                    Context = (PawnGenerationContext)contextInfo.GetValue(part),
                    Chance = (float)chanceInfo.GetValue(part)
                });
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Designations, nameof(Designations), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Designations ??= new List<DesignationEntry>();
                Designations.RemoveAll(d => d == null);
            }
        }

        public class DesignationEntry : IExposable
        {
            public RV2DesignationDef Designation;
            public bool Enabled = true;
            public PawnGenerationContext Context = PawnGenerationContext.All;
            public float Chance = 1f;

            public string DesignationLabel => Designation != null ? DesignationUtils.GetDesignationLabel(Designation) : "Playwright.Components.SpecialConditions.Compat_RV2_ForcedDesignations.Choose".Translate().ToString();
            public string ContextLabel => Context.Translate();

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Designation, nameof(Designation));
                Scribe_Values.Look(ref Enabled, nameof(Enabled), true);
                Scribe_Values.Look(ref Context, nameof(Context), PawnGenerationContext.All);
                Scribe_Values.Look(ref Chance, nameof(Chance), 1f);
            }
        }
    }
}
