using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class PermanentGameConditionsSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.PermanentGameConditions";

        public List<GameConditionDef> PermanentGameConditions = new List<GameConditionDef>();

        private IEnumerable<GameConditionDef> GetAllowedGameConditions()
        {
            return DefDatabase<GameConditionDef>.AllDefs
                .Where(def => def.canBePermanent)
                .Where(def => !PermanentGameConditions.Contains(def));
        }

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            if (specialConditionContentListing.ButtonText("Playwright.Components.SpecialConditions.PermanentGameConditions.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();

                foreach (var gameConditionDef in GetAllowedGameConditions())
                {
                    options.Add(new FloatMenuOption(gameConditionDef.LabelCap, () =>
                    {
                        PermanentGameConditions.Add(gameConditionDef);
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(specialConditionContentListing, PermanentGameConditions, def => def.LabelCap, def => PermanentGameConditions.Remove(def));
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (var gameConditionDef in PermanentGameConditions)
            {
                if (gameConditionDef == null)
                {
                    continue;
                }
                scenarioParts.Add(ScenPartUtils.MakePermaGameConditionPart(gameConditionDef));
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            var gameConditionInfo = AccessTools.Field(typeof(ScenPart_PermaGameCondition), "gameCondition");
            return context.TryClaimEntries(this, PermanentGameConditions, context.RemainingOfDef<ScenPart_PermaGameCondition>(DefOfs.ScenPartDefOf.PermanentGameCondition),
                part => gameConditionInfo.GetValue(part) as GameConditionDef);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref PermanentGameConditions, nameof(PermanentGameConditions), LookMode.Def);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Defs from mods that are no longer loaded come back as null
                PermanentGameConditions = PermanentGameConditions ?? new List<GameConditionDef>();
                PermanentGameConditions.RemoveAll(def => def == null);
            }
        }
    }
}
