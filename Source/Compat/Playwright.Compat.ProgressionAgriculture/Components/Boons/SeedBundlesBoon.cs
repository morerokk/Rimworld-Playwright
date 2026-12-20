using HarmonyLib;
using ProgressionAgriculture;
using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.ProgressionAgriculture.Components.Boons
{
    public class SeedBundlesBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_ProgressionAgriculture_SeedBundles";

        public List<ThingDef> SeedBundles = new List<ThingDef>();
        public int RandomSeedBundles = 2;
        private string RandomSeedBundlesBuffer = "2";

        private IEnumerable<ThingDef> PossibleSeedBundles()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(thingDef => thingDef.thingCategories?.Contains(DefOfs.ThingCategoryDefOf.SeedBundles) == true)
                // A crop can only be unlocked once, so a second bundle of the same crop would be useless
                .Where(thingDef => !SeedBundles.Contains(thingDef))
                .OrderBy(thingDef => thingDef.label);
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            boonContentListing.Gap();
            // Label on the left, number entry on the right
            Rect randomSeedBundlesRect = boonContentListing.GetRect(24f);
            TooltipHandler.TipRegion(randomSeedBundlesRect, "Playwright.Components.Boons.Compat_ProgressionAgriculture_SeedBundles.RandomSeedBundles.Help".Translate());
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(randomSeedBundlesRect.LeftHalf(), "Playwright.Components.Boons.Compat_ProgressionAgriculture_SeedBundles.RandomSeedBundles".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.IntEntry(randomSeedBundlesRect.RightHalf(), ref RandomSeedBundles, ref RandomSeedBundlesBuffer, 1);
            if (RandomSeedBundles < 0)
            {
                RandomSeedBundles = 0;
                RandomSeedBundlesBuffer = "0";
            }
            boonContentListing.Gap();

            if (boonContentListing.ButtonText("Playwright.Components.Boons.Compat_ProgressionAgriculture_SeedBundles.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (ThingDef seedBundleDef in PossibleSeedBundles())
                {
                    options.Add(new FloatMenuOption(seedBundleDef.LabelCap, () =>
                    {
                        SeedBundles.Add(seedBundleDef);
                    }, seedBundleDef.uiIcon, seedBundleDef.uiIconColor));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(boonContentListing, SeedBundles, thingDef => thingDef.LabelCap, thingDef => thingDef.uiIcon, thingDef => thingDef.uiIconColor, thingDef => SeedBundles.Remove(thingDef));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ThingDef seedBundleDef in SeedBundles)
            {
                var part = (ScenPart_StartingSeeds)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.Ferny_StartingSeeds);
                part.thingDef = seedBundleDef;
                scenarioParts.Add(part);
            }

            if (RandomSeedBundles > 0)
            {
                ScenPart randomPart = ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.RandomSeedBundles);
                FieldInfo countInfo = AccessTools.Field(randomPart.GetType(), "_itemCount");
                countInfo.SetValue(randomPart, RandomSeedBundles);
                scenarioParts.Add(randomPart);
            }
        }

        /// <summary>
        /// True if the part is a seed bundle part, which should be replaced by this Boon.
        /// </summary>
        public static bool IsSeedBundlePart(ScenPart part)
        {
            return part.def == DefOfs.ScenPartDefOf.Ferny_StartingSeeds || part.def == DefOfs.ScenPartDefOf.RandomSeedBundles;
        }

        /// <summary>
        /// Creates a boon pre-filled with the seed bundles that Progression: Agriculture patched into the given scenario.
        /// Returns null if the scenario has no seed bundle parts.
        /// </summary>
        public static SeedBundlesBoon FromScenario(Scenario scenario)
        {
            var seedParts = scenario.AllParts
                .Where(IsSeedBundlePart)
                .ToList();
            if (seedParts.Count == 0)
            {
                return null;
            }

            // Use the scenario's random seed bundles (if any) instead of the boon's default amount
            var boon = new SeedBundlesBoon() { RandomSeedBundles = 0 };
            foreach (ScenPart part in seedParts)
            {
                if (part is ScenPart_StartingSeeds startingSeedsPart)
                {
                    if (startingSeedsPart.thingDef != null && !boon.SeedBundles.Contains(startingSeedsPart.thingDef))
                    {
                        boon.SeedBundles.Add(startingSeedsPart.thingDef);
                    }
                }
                else
                {
                    FieldInfo countInfo = AccessTools.Field(part.GetType(), "_itemCount");
                    boon.RandomSeedBundles += (int)countInfo.GetValue(part);
                }
            }
            boon.RandomSeedBundlesBuffer = boon.RandomSeedBundles.ToString();

            return boon;
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart randomPart = context.RemainingOfDef<ScenPart>(DefOfs.ScenPartDefOf.RandomSeedBundles).FirstOrDefault();
            RandomSeedBundles = 0;
            if (randomPart != null)
            {
                RandomSeedBundles = (int)AccessTools.Field(randomPart.GetType(), "_itemCount").GetValue(randomPart);
            }
            RandomSeedBundlesBuffer = RandomSeedBundles.ToString();

            SeedBundles.Clear();
            context.CollectEntries(this, SeedBundles, context.RemainingOfDef<ScenPart_StartingSeeds>(DefOfs.ScenPartDefOf.Ferny_StartingSeeds), part => part.thingDef);
            return (SeedBundles.Count > 0 || RandomSeedBundles > 0) && context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref SeedBundles, nameof(SeedBundles), LookMode.Def);
            Scribe_Values.Look(ref RandomSeedBundles, nameof(RandomSeedBundles), 2);
            RandomSeedBundlesBuffer = RandomSeedBundles.ToString();

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SeedBundles = SeedBundles ?? new List<ThingDef>();
                SeedBundles.RemoveAll(thingDef => thingDef == null);
            }
        }
    }
}
