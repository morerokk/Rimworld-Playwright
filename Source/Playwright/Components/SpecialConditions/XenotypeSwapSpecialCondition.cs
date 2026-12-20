using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class XenotypeSwapSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.XenotypeSwap";
        public override bool IsAvailable => ModsConfig.BiotechActive;
        public override bool HasHelp => true;

        public List<XenotypeReplacement> XenotypeReplacements = new List<XenotypeReplacement>();
        public List<CustomXenotypeReplacement> CustomXenotypeReplacements = new List<CustomXenotypeReplacement>();

        private string GetXenotypeLabel(XenotypeDef xenotypeDef)
        {
            return xenotypeDef != null ? xenotypeDef.LabelCap.ToString() : "-";
        }

        private string GetXenotypeLabel(CustomXenotype customXenotype)
        {
            return customXenotype != null ? customXenotype.name : "-";
        }

        private IEnumerable<XenotypeDef> GetSelectableFromXenotypes(XenotypeReplacement currentReplacement)
        {
            // Only allow a xenotype to be selected if it's not already in use,
            // unless the current row is the one that's using it
            List<XenotypeDef> otherReplacementTakenXenotypeDefs = XenotypeReplacements
                .Where(x => x != currentReplacement && x.From != null)
                .Select(x => x.From)
                .ToList();

            return DefDatabase<XenotypeDef>.AllDefs
                .Where(def => !otherReplacementTakenXenotypeDefs.Contains(def));
        }

        private IEnumerable<XenotypeDef> GetSelectableFromXenotypes(CustomXenotypeReplacement currentReplacement)
        {
            List<XenotypeDef> otherReplacementTakenXenotypeDefs = CustomXenotypeReplacements
                .Where(x => x != currentReplacement && x.From != null)
                .Select(x => x.From)
                .ToList();

            return DefDatabase<XenotypeDef>.AllDefs
                .Where(def => !otherReplacementTakenXenotypeDefs.Contains(def));
        }

        private IEnumerable<XenotypeDef> GetSelectableToXenotypes(XenotypeReplacement currentReplacement)
        {
            // Allow all xenotypes to be selected, except the one already present in From
            if (currentReplacement.From == null)
            {
                return DefDatabase<XenotypeDef>.AllDefs;
            }
            return DefDatabase<XenotypeDef>.AllDefsListForReading
                .Where(def => def != currentReplacement.From);
        }

        private List<CustomXenotype> GetCustomXenotypes()
        {
            return CharacterCardUtility.CustomXenotypesForReading;
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (XenotypeReplacement replacement in XenotypeReplacements)
            {
                if (replacement.From == null || replacement.To == null)
                {
                    Log.Warning("[Playwright] XenotypeReplacement had a null From/To entry, skipping");
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakeReplaceXenotypePart(replacement.From, replacement.To, 1f, PawnGenerationContext.All));
            }

            foreach (CustomXenotypeReplacement customReplacement in CustomXenotypeReplacements)
            {
                if (customReplacement.From == null || customReplacement.ToCustom == null)
                {
                    Log.Warning("[Playwright] CustomXenotypeReplacement had a null From/ToCustom entry, skipping");
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakeReplaceXenotypeWithCustomPart(customReplacement.From, customReplacement.ToCustom, 1f, PawnGenerationContext.All));
            }
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.XenotypeSwap.Add".Translate()))
            {
                XenotypeReplacements.Add(new XenotypeReplacement());
                SoundUtils.PlayAdd();
            }

            DoXenotypesContent(specialConditionContentListing);

            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.XenotypeSwap.AddCustom".Translate()))
            {
                CustomXenotypeReplacements.Add(new CustomXenotypeReplacement());
                SoundUtils.PlayAdd();
            }

            DoCustomXenotypesContent(specialConditionContentListing);
        }

        private void DoXenotypesContent(Listing_AutoFitVertical specialConditionContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (XenotypeReplacement replacement in XenotypeReplacements.ToList())
            {
                Rect rect = specialConditionContentListing.GetRect(35f);
                // UI divided into (Button) (Text) (Button) each 30% wide, last 10% taken up by (DeleteButton)
                float colWidth = rect.width * 0.3f;
                // From
                Rect fromButtonRect = new Rect(rect)
                {
                    width = colWidth
                };
                if (Widgets.ButtonText(fromButtonRect, GetXenotypeLabel(replacement.From)))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var xenotypeDef in GetSelectableFromXenotypes(replacement))
                    {
                        options.Add(new FloatMenuOption(xenotypeDef.LabelCap, () => replacement.From = xenotypeDef, xenotypeDef.Icon, Color.white));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                // Replacement text
                Rect replacesRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth
                };
                string replacesText = "Playwright.Components.SpecialConditions.XenotypeSwap.ReplacedBy".Translate();
                Rect replacesRectCentered = PlaywrightDrawHelper.GetCenteredLabelRect(replacesRect, replacesText);
                Widgets.Label(replacesRectCentered, replacesText);
                // To
                Rect toButtonRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth * 2
                };
                if (Widgets.ButtonText(toButtonRect, GetXenotypeLabel(replacement.To)))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var xenotypeDef in GetSelectableToXenotypes(replacement))
                    {
                        options.Add(new FloatMenuOption(xenotypeDef.LabelCap, () => replacement.To = xenotypeDef, xenotypeDef.Icon, Color.white));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.1f,
                    x = rect.x + colWidth * 3
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    XenotypeReplacements.Remove(replacement);
                    SoundUtils.PlayRemove();
                }

                if (replacement.From == replacement.To)
                {
                    replacement.From = null;
                }
            }
        }

        private void DoCustomXenotypesContent(Listing_AutoFitVertical specialConditionContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (CustomXenotypeReplacement customReplacement in CustomXenotypeReplacements.ToList())
            {
                Rect rect = specialConditionContentListing.GetRect(35f);
                // UI divided into (Button) (Text) (Button) each 30% wide, last 10% taken up by (DeleteButton)
                float colWidth = rect.width * 0.3f;
                // From
                Rect fromButtonRect = new Rect(rect)
                {
                    width = colWidth
                };
                if (Widgets.ButtonText(fromButtonRect, GetXenotypeLabel(customReplacement.From)))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var xenotypeDef in GetSelectableFromXenotypes(customReplacement))
                    {
                        options.Add(new FloatMenuOption(xenotypeDef.LabelCap, () => customReplacement.From = xenotypeDef, xenotypeDef.Icon, Color.white));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                // Replacement text
                Rect replacesRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth
                };
                string replacesText = "Playwright.Components.SpecialConditions.XenotypeSwap.ReplacedBy".Translate();
                Rect replacesRectCentered = PlaywrightDrawHelper.GetCenteredLabelRect(replacesRect, replacesText);
                Widgets.Label(replacesRectCentered, replacesText);
                // To
                Rect toButtonRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth * 2
                };
                if (Widgets.ButtonText(toButtonRect, GetXenotypeLabel(customReplacement.ToCustom)))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var customXenotype in GetCustomXenotypes())
                    {
                        options.Add(new FloatMenuOption(customXenotype.name, () => customReplacement.ToCustom = customXenotype, customXenotype.IconDef.Icon, Color.white));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.1f,
                    x = rect.x + colWidth * 3
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    CustomXenotypeReplacements.Remove(customReplacement);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            XenotypeReplacements.Clear();
            CustomXenotypeReplacements.Clear();

            int found = context.CollectEntries(this, XenotypeReplacements, context.RemainingOfDef<ReplaceXenotype>(DefOfs.ScenPartDefOf.Playwright_ReplaceXenotype), part =>
                part.FromXenotype == null || part.ToXenotype == null ? null : new XenotypeReplacement()
                {
                    From = part.FromXenotype,
                    To = part.ToXenotype
                });
            found += context.CollectEntries(this, CustomXenotypeReplacements, context.RemainingOfDef<ReplaceXenotypeWithCustom>(DefOfs.ScenPartDefOf.Playwright_ReplaceXenotypeWithCustom), part =>
                part.FromXenotype == null || part.ToCustomXenotype == null ? null : new CustomXenotypeReplacement()
                {
                    From = part.FromXenotype,
                    ToCustom = part.ToCustomXenotype
                });

            return found > 0 && context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref XenotypeReplacements, nameof(XenotypeReplacements), LookMode.Deep);
            Scribe_Collections.Look(ref CustomXenotypeReplacements, nameof(CustomXenotypeReplacements), LookMode.Deep);
        }

        public class XenotypeReplacement : IExposable
        {
            public XenotypeDef From;
            public XenotypeDef To;

            public void ExposeData()
            {
                Scribe_Defs.Look(ref From, nameof(From));
                Scribe_Defs.Look(ref To, nameof(To));
            }
        }

        public class CustomXenotypeReplacement : IExposable
        {
            public XenotypeDef From;
            public CustomXenotype ToCustom;

            public void ExposeData()
            {
                Scribe_Defs.Look(ref From, nameof(From));
                // I chose to expose it with Scribe_Deep so that the scenario continues to work as it was originally made.
                // That way, the scenario won't break if the custom xenotype is deleted later.
                // This does mean that the "To Custom" selection has to be re-selected if the xenotype is updated.
                Scribe_Deep.Look(ref ToCustom, nameof(ToCustom));
            }
        }
    }
}
