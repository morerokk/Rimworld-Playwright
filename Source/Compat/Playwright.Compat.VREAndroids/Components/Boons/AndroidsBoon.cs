using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Exceptions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace Rokk.Playwright.Compat.VREAndroids.Components.Boons
{
    public class AndroidsBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_VREAndroids_Androids";

        public int Amount = 3;
        private string AmountBuffer = "3";
        public bool StartWithResearch = true;

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            boonContentListing.Label("Playwright.Components.Boons.Compat_VREAndroids_Androids.Amount".Translate());
            boonContentListing.IntEntry(ref Amount, ref AmountBuffer, 1, 0);
            boonContentListing.CheckboxLabeled("Playwright.Components.Boons.Compat_VREAndroids_Androids.StartWithAndroidResearch".Translate(), ref StartWithResearch, "Playwright.Components.Boons.Compat_VREAndroids_Androids.StartWithAndroidResearch.Help".Translate());
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            if (Amount > 0)
            {
                ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs kindsConfigurePart = null;

                ScenPart_ConfigPage_ConfigureStartingPawns regularConfigurePart = scenarioParts
                    .Where(part => part.def == ScenPartDefOf.ConfigPage_ConfigureStartingPawns)
                    .Cast<ScenPart_ConfigPage_ConfigureStartingPawns>()
                    .FirstOrDefault();

                // We need either a ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes or a ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs to add androids specifically.
                // If we have a regular ScenPart_ConfigPage_ConfigureStartingPawns, convert it to the pawnkinds variant.
                // When we have the pawnkinds variant, add the androids kind to it as requirement.
                // If we have a xenotype variant, add the basic android xenotype to it as requirement.
                // Anything else is not supported.

                // We choose to convert it to pawnkinds and not xenotypes, because pawnkinds is used by more stuff,
                // especially The Mechanitor scenario/origin and Mechanoids boon, which are likely to be used together with this.

                // (Holy shit this is ass. At least the mechanitor start is supported now, so we support everything except "The Anomaly" start.)

                if (regularConfigurePart != null)
                {
                    // Configpage is default, convert to kind defs
                    kindsConfigurePart = ScenPartUtils.ConvertConfigureStartingPawnsToKindDefs(regularConfigurePart, ScenPartUtils.GetBasicStartingPawnKind(scenario));
                    scenarioParts.Remove(regularConfigurePart);
                    scenarioParts.Add(kindsConfigurePart);
                }
                else
                {
                    // Try to find existing kind defs config page
                    kindsConfigurePart = scenarioParts
                        .Where(part => part.def == Playwright.DefOfs.ScenPartDefOf.ConfigurePawnsKindDefs)
                        .Cast<ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs>()
                        .FirstOrDefault();
                }

                if (kindsConfigurePart != null)
                {
                    // We have a kind defs config page, add android pawnkind and done
                    kindsConfigurePart.pawnChoiceCount += Amount;
                    kindsConfigurePart.kindCounts.Add(new PawnKindCount()
                    {
                        count = Amount,
                        countBuffer = Amount.ToString(),
                        requiredAtStart = true,
                        kindDef = DefOfs.PawnKindDefOf.VREA_AndroidBasic
                    });
                }
                else
                {
                    // We might have a xenotype config page, check
                    // If we do, add android xenotype and done
                    // If we don't, error
                    ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes xenotypesConfigurePart = scenarioParts
                        .Where(part => part.def == Playwright.DefOfs.ScenPartDefOf.ConfigurePawnsXenotypes)
                        .Cast<ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes>()
                        .FirstOrDefault();
                    if (xenotypesConfigurePart == null)
                    {
                        throw new PlaywrightBuilderException("Playwright.Components.Boons.Compat_VREAndroids_Androids.ErrorUnsupportedConfigPage".Translate());
                    }

                    xenotypesConfigurePart.pawnChoiceCount += Amount;
                    xenotypesConfigurePart.xenotypeCounts.Add(new XenotypeCount()
                    {
                        count = Amount,
                        countBuffer = Amount.ToString(),
                        requiredAtStart = true,
                        xenotype = DefOfs.XenotypeDefOf.VREA_AndroidBasic
                    });
                    xenotypesConfigurePart.overrideKinds.Add(new XenotypePawnKind()
                    {
                        xenotype = DefOfs.XenotypeDefOf.VREA_AndroidBasic,
                        pawnKind = DefOfs.PawnKindDefOf.VREA_AndroidBasic
                    });
                }
            }

            if (StartWithResearch)
            {
                // Add research if it doesn't exist yet
                var existingResearchParts = scenarioParts
                    .Where(part => part.def == Playwright.DefOfs.ScenPartDefOf.StartingResearch)
                    .Cast<ScenPart_StartingResearch>()
                    .ToList();

                // The private access modifier circus
                bool neutroamineFound = false;
                bool androidtechFound = false;
                FieldInfo projectInfo = AccessTools.Field(typeof(ScenPart_StartingResearch), "project");
                foreach (ScenPart_StartingResearch researchPart in existingResearchParts)
                {
                    ResearchProjectDef researchProject = (ResearchProjectDef)projectInfo.GetValue(researchPart);
                    if (researchProject == DefOfs.ResearchProjectDefOf.VREA_NeutroamineLogistics)
                    {
                        neutroamineFound = true;
                    }
                    if (researchProject == DefOfs.ResearchProjectDefOf.VREA_AndroidTech)
                    {
                        androidtechFound = true;
                    }
                }

                if (!neutroamineFound)
                {
                    scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(DefOfs.ResearchProjectDefOf.VREA_NeutroamineLogistics));
                }
                if (!androidtechFound)
                {
                    scenarioParts.Add(ScenPartUtils.MakeStartingResearchPart(DefOfs.ResearchProjectDefOf.VREA_AndroidTech));
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Amount, nameof(Amount), 3);
            Scribe_Values.Look(ref StartWithResearch, nameof(StartWithResearch), true);
            AmountBuffer = Amount.ToString();
        }
    }
}
