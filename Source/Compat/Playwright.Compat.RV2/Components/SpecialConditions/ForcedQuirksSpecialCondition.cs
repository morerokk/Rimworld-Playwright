using RimVore2;
using RimWorld;
using Rokk.Playwright.Compat.RV2.ScenParts;
using Rokk.Playwright.Components.SpecialConditions;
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
    public class ForcedQuirksSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.Compat_RV2_ForcedQuirks";
        public override bool HasHelp => true;

        public List<QuirkEntry> Quirks = new List<QuirkEntry>();

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            if (!RV2Mod.Settings.features.VoreQuirksEnabled)
            {
                GUI.color = ColorLibrary.RedReadable;
                specialConditionContentListing.Label("Playwright.Components.SpecialConditions.Compat_RV2_ForcedQuirks.QuirksDisabled".Translate());
                GUI.color = Color.white;
            }

            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.Compat_RV2_ForcedQuirks.Add".Translate()))
            {
                Quirks.Add(new QuirkEntry());
                SoundUtils.PlayAdd();
            }

            DoQuirksContents(specialConditionContentListing);
        }

        private void DoQuirksContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            float oldWidth = specialConditionContentListing.ColumnWidth;
            specialConditionContentListing.ColumnWidth *= 0.9f;

            foreach (QuirkEntry quirk in Quirks.ToList())
            {
                specialConditionContentListing.GapLine();
                // Draw buttons (select quirk), (select pawn generation context)
                Rect rowRect = specialConditionContentListing.GetRect(35f);

                Rect quirkButtonRect = new Rect(rowRect);
                quirkButtonRect.width *= 0.4f;
                if (Widgets.ButtonText(quirkButtonRect, quirk.QuirkLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var (pool, quirkDef) in QuirkUtils.GetSelectableQuirks())
                    {
                        options.Add(new FloatMenuOption(pool.LabelCap + ": " + quirkDef.LabelCap, () =>
                        {
                            quirk.Quirk = quirkDef;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                if (quirk.Quirk != null && !quirk.Quirk.description.NullOrEmpty())
                {
                    TooltipHandler.TipRegion(quirkButtonRect, quirk.Quirk.description);
                }

                Rect contextButtonRect = new Rect(rowRect);
                contextButtonRect.width *= 0.4f;
                contextButtonRect.x += quirkButtonRect.width;
                if (Widgets.ButtonText(contextButtonRect, quirk.ContextLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (PawnGenerationContext context in Enum.GetValues(typeof(PawnGenerationContext)))
                    {
                        options.Add(new FloatMenuOption(context.Translate(), () =>
                        {
                            quirk.Context = context;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }

                Rect deleteButtonRect = new Rect(rowRect);
                deleteButtonRect.width *= 0.2f;
                deleteButtonRect.x += quirkButtonRect.width + contextButtonRect.width;
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Quirks.Remove(quirk);
                    SoundUtils.PlayRemove();
                }

                // Finally, draw a chance slider on a new line
                quirk.Chance = specialConditionContentListing.SliderLabeled("Playwright.ChancePercentage".Translate(quirk.Chance * 100f), quirk.Chance, 0f, 1f, 0.25f, "Playwright.Components.SpecialConditions.Compat_RV2_ForcedQuirks.Chance.Help".Translate());
                quirk.Chance = MathF.Round(quirk.Chance, 2);
            }

            specialConditionContentListing.ColumnWidth = oldWidth;
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (var quirkEntry in Quirks)
            {
                if (quirkEntry.Quirk == null)
                {
                    continue;
                }
                scenarioParts.Add(ForcedQuirk.MakeForcedQuirkPart(quirkEntry.Quirk, quirkEntry.Context, quirkEntry.Chance));
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Quirks, nameof(Quirks), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Quirks ??= new List<QuirkEntry>();
                Quirks.RemoveAll(q => q == null);
            }
        }

        public class QuirkEntry : IExposable
        {
            public QuirkDef Quirk;
            public PawnGenerationContext Context = PawnGenerationContext.All;
            public float Chance = 1f;

            public string QuirkLabel => Quirk != null ? QuirkUtils.GetQuirkLabel(Quirk) : "Playwright.Components.SpecialConditions.Compat_RV2_ForcedQuirks.Choose".Translate().ToString();
            public string ContextLabel => Context.Translate();

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Quirk, nameof(Quirk));
                Scribe_Values.Look(ref Context, nameof(Context), PawnGenerationContext.All);
                Scribe_Values.Look(ref Chance, nameof(Chance), 1f);
            }
        }
    }
}
