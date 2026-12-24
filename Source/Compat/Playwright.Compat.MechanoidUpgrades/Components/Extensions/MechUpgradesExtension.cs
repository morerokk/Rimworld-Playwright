using HarmonyLib;
using MU;
using RimWorld;
using Rokk.Playwright.Components;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.MechanoidUpgrades.Components.Extensions
{
    /// <summary>
    /// Lets the player choose upgrades for the mechs of the Mechanoids boon.
    /// </summary>
    /// <remarks>
    /// Mechanoid Upgrades gives the same upgrades to every starting mech of the same kind, so they can't be chosen for each mech separately.
    /// </remarks>
    public class MechUpgradesExtension : ComponentExtension<MechanoidsBoon>
    {
        // Can't be used directly, as Mechanoid Upgrades is built against a different version of the Unity assemblies than our reference package
        private static readonly FieldInfo UiIconField = AccessTools.Field(typeof(MechUpgradeDef), "uiIcon");

        public List<MechUpgradesEntry> Entries = new List<MechUpgradesEntry>();

        private static bool IsUpgradable(PawnKindDef mechKind)
        {
            return mechKind.race.HasComp<CompUpgradableMechanoid>();
        }

        /// <summary>
        /// Upgrades that fit on the mech, together with the upgrades that were already chosen for it.
        /// </summary>
        private static IEnumerable<MechUpgradeDef> PossibleUpgrades(MechUpgradesEntry entry)
        {
            // Only the defs of these are looked at. MechUpgradeUtility.MakeUpgrade is for upgrades in an actual game.
            List<MechUpgrade> chosenUpgrades = entry.Upgrades
                .Select(upgradeDef => new MechUpgrade() { def = upgradeDef })
                .ToList();
            return DefDatabase<MechUpgradeDef>.AllDefs
                .Where(upgradeDef => upgradeDef.CanAdd(entry.MechKind.race, chosenUpgrades).Accepted)
                .OrderBy(upgradeDef => upgradeDef.label);
        }

        /// <summary>
        /// How many upgrade points a mech can have. Same calculation as the "upgradability" stat, but that one only works for a mech that exists.
        /// </summary>
        private static int GetMaxUpgradePoints(PawnKindDef mechKind)
        {
            RaceProperties race = mechKind.race.race;
            float bodySize = race.baseBodySize * race.lifeStageAges.Last().def.bodySizeFactor;
            float bodySizeFactor = (bodySize * 2f + 1f) / 3f;
            float weightClassFactor = race.mechWeightClass?.GetModExtension<MechWeightClassExtension>()?.upgradabilityFactor ?? 1f;
            return Mathf.RoundToInt(MechUpgradeUtility.Settings.baseUpgradability * bodySizeFactor * weightClassFactor);
        }

        public override void DoSettingsContents(Listing_AutoFitVertical listing)
        {
            // If the last mech of a kind is removed, its upgrades go with it
            Entries.RemoveAll(entry => !Component.MechKinds.Contains(entry.MechKind));

            List<PawnKindDef> upgradableKinds = Component.MechKinds
                .Distinct()
                .Where(IsUpgradable)
                .ToList();
            if (upgradableKinds.Count == 0)
            {
                return;
            }

            listing.Gap();
            listing.Label("Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades".Translate(), tooltip: "Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades.Help".Translate());
            foreach (PawnKindDef mechKind in upgradableKinds)
            {
                MechUpgradesEntry entry = Entries.FirstOrDefault(e => e.MechKind == mechKind);
                if (entry == null)
                {
                    entry = new MechUpgradesEntry() { MechKind = mechKind };
                    Entries.Add(entry);
                }
                DoMechContents(listing, entry);
            }
        }

        private void DoMechContents(Listing_AutoFitVertical listing, MechUpgradesEntry entry)
        {
            Rect rect = listing.GetRect(30f);

            // Mech and its points
            int mechCount = Component.MechKinds.Count(mechKind => mechKind == entry.MechKind);
            int points = entry.Upgrades.Sum(upgradeDef => upgradeDef.upgradePoints);
            int maxPoints = GetMaxUpgradePoints(entry.MechKind);
            Rect labelRect = rect.LeftPart(0.6f);
            Text.Anchor = TextAnchor.MiddleLeft;
            if (points > maxPoints)
            {
                GUI.color = Color.yellow;
                TooltipHandler.TipRegion(labelRect, "Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades.TooManyPoints".Translate());
            }
            Widgets.Label(labelRect, "Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades.Mech".Translate(entry.MechKind.LabelCap, mechCount, points, maxPoints));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            // Add button
            if (Widgets.ButtonText(rect.RightPart(0.4f), "Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades.Add".Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (MechUpgradeDef upgradeDef in PossibleUpgrades(entry))
                {
                    options.Add(new FloatMenuOption(GetUpgradeLabel(upgradeDef), () =>
                    {
                        entry.Upgrades.Add(upgradeDef);
                    }, GetUpgradeIcon(upgradeDef), Color.white));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            PlaywrightDrawHelper.DrawComponentSimpleItems(listing, entry.Upgrades, GetUpgradeLabel, GetUpgradeIcon, upgradeDef => Color.white, upgradeDef => entry.Upgrades.Remove(upgradeDef));
            listing.Gap(6f);
        }

        private static string GetUpgradeLabel(MechUpgradeDef upgradeDef)
        {
            return "Playwright.Components.Boons.Mechanoids.Compat_MU_Upgrades.Upgrade".Translate(upgradeDef.LabelCap, upgradeDef.upgradePoints);
        }

        private static Texture2D GetUpgradeIcon(MechUpgradeDef upgradeDef)
        {
            return UiIconField.GetValue(upgradeDef) as Texture2D;
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (MechUpgradesEntry entry in Entries)
            {
                if (entry.Upgrades.Count == 0 || !Component.MechKinds.Contains(entry.MechKind))
                {
                    continue;
                }
                var part = (ScenPart_Upgrades)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.MU_UpgradeStartingMech);
                part.mechs = new List<PawnKindDef>() { entry.MechKind };
                part.upgrades = entry.Upgrades.ToList();
                scenarioParts.Add(part);
            }
        }

        public override void Import(ScenarioImportContext context)
        {
            Entries.Clear();
            foreach (ScenPart_Upgrades part in context.RemainingOfDef<ScenPart_Upgrades>(DefOfs.ScenPartDefOf.MU_UpgradeStartingMech))
            {
                // Parts for several mechs at once can't be shown the same way here, those stay custom parts
                if (part.mechs.Count != 1 || part.upgrades.Count == 0)
                {
                    continue;
                }
                PawnKindDef mechKind = part.mechs[0];
                if (!Component.MechKinds.Contains(mechKind) || Entries.Any(entry => entry.MechKind == mechKind))
                {
                    continue;
                }
                Entries.Add(new MechUpgradesEntry()
                {
                    MechKind = mechKind,
                    Upgrades = part.upgrades.ToList()
                });
                context.Consume(part);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Entries, nameof(Entries), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Entries = Entries ?? new List<MechUpgradesEntry>();
                Entries.RemoveAll(entry => entry?.MechKind == null);
            }
        }

        public class MechUpgradesEntry : IExposable
        {
            public PawnKindDef MechKind;
            public List<MechUpgradeDef> Upgrades = new List<MechUpgradeDef>();

            public void ExposeData()
            {
                Scribe_Defs.Look(ref MechKind, nameof(MechKind));
                Scribe_Collections.Look(ref Upgrades, nameof(Upgrades), LookMode.Def);
                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    Upgrades = Upgrades ?? new List<MechUpgradeDef>();
                    Upgrades.RemoveAll(upgradeDef => upgradeDef == null);
                }
            }
        }
    }
}
