using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Extensions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using TabulaRasa;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Compat.TabulaRasa.Components.Boons
{
    /// <summary>
    /// Specific pawns join the colony after some time.
    /// </summary>
    public class ReinforcementsBoon : BoonComponent
    {
        public override string Id => "Boons.Compat_TabulaRasa_Reinforcements";
        public override bool HasHelp => true;

        public List<ReinforcementEntry> Reinforcements = new List<ReinforcementEntry>()
        {
            new ReinforcementEntry()
        };

        private static IEnumerable<PawnKindDef> PossiblePawnKinds()
        {
            return DefDatabase<PawnKindDef>.AllDefs
                .Where(kindDef => kindDef.RaceProps.Humanlike)
                .OrderBy(kindDef => kindDef.label);
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.Add".Translate()))
            {
                Reinforcements.Add(new ReinforcementEntry());
                SoundUtils.PlayAdd();
            }

            foreach (ReinforcementEntry entry in Reinforcements.ToList())
            {
                DoReinforcementContents(boonContentListing, entry);
            }
        }

        private void DoReinforcementContents(Listing_AutoFitVertical boonContentListing, ReinforcementEntry entry)
        {
            boonContentListing.GapLine();

            // Pawn kind
            Rect deleteButtonRect = boonContentListing.GetRect(0f);
            deleteButtonRect.height = 25f;
            if (boonContentListing.ButtonText(PlaywrightUtils.GetPawnKindLabel(entry.PawnKind), widthPct: 0.75f))
            {
                var options = new List<FloatMenuOption>();
                foreach (PawnKindDef kindDef in PossiblePawnKinds())
                {
                    options.Add(new FloatMenuOption(PlaywrightUtils.GetPawnKindLabel(kindDef), () =>
                    {
                        entry.PawnKind = kindDef;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            // Timing
            boonContentListing.TextFieldNumericLabeled("Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.Days".Translate(), ref entry.Days, ref entry.DaysBuffer, 0f);
            boonContentListing.CheckboxLabeled("Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.Repeat".Translate(), ref entry.Repeat, "Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.Repeat.Help".Translate());

            // Colony size limit
            boonContentListing.TextFieldNumericLabeled("Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.MaxColonists".Translate(), ref entry.MaxColonists, ref entry.MaxColonistsBuffer, 0f);

            // Arrival method
            if (boonContentListing.ButtonTextLabeled("Playwright.Components.Boons.Compat_TabulaRasa_Reinforcements.ArrivalMethod".Translate(), entry.ArriveMethod.Translate()))
            {
                var options = new List<FloatMenuOption>();
                // The only ones that Tabula Rasa supports
                foreach (PlayerPawnsArriveMethod arriveMethod in new[] { PlayerPawnsArriveMethod.Standing, PlayerPawnsArriveMethod.DropPods })
                {
                    options.Add(new FloatMenuOption(arriveMethod.Translate(), () =>
                    {
                        entry.ArriveMethod = arriveMethod;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
            {
                Reinforcements.Remove(entry);
                SoundUtils.PlayRemove();
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ReinforcementEntry entry in Reinforcements)
            {
                var part = (ScenPart_ReinforcementJoins)ScenarioMaker.MakeScenPart(DefOfs.ScenPartDefOf.TabulaRasa_ReinforcementJoins);
                part.pawnKind = entry.PawnKind;
                part.intervalDays = entry.Days;
                part.repeat = entry.Repeat;
                part.maxPawns = entry.MaxColonists;
                part.arrivalMode = entry.ArriveMethod;
                scenarioParts.Add(part);
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaimEntries(this, Reinforcements, context.RemainingOfDef<ScenPart_ReinforcementJoins>(DefOfs.ScenPartDefOf.TabulaRasa_ReinforcementJoins), part =>
            {
                if (part.pawnKind == null)
                {
                    return null;
                }
                return new ReinforcementEntry()
                {
                    PawnKind = part.pawnKind,
                    Days = part.intervalDays,
                    DaysBuffer = part.intervalDays.ToString(),
                    Repeat = part.repeat,
                    MaxColonists = part.maxPawns,
                    MaxColonistsBuffer = part.maxPawns.ToString(),
                    ArriveMethod = part.arrivalMode
                };
            });
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Reinforcements, nameof(Reinforcements), LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                Reinforcements = Reinforcements ?? new List<ReinforcementEntry>();
                Reinforcements.RemoveAll(entry => entry?.PawnKind == null);
            }
        }

        public class ReinforcementEntry : IExposable
        {
            public PawnKindDef PawnKind = PawnKindDefOf.Colonist;
            /// <summary>
            /// How long it takes for the pawn to join, and also how long it takes for the next one if <see cref="Repeat"/> is true.
            /// </summary>
            public float Days = 15f;
            public string DaysBuffer = "15";
            public bool Repeat = true;
            /// <summary>
            /// Nobody joins while the colony has at least this many colonists. 0 means there is no limit.
            /// </summary>
            public int MaxColonists = 0;
            public string MaxColonistsBuffer = "0";
            public PlayerPawnsArriveMethod ArriveMethod = PlayerPawnsArriveMethod.DropPods;

            public void ExposeData()
            {
                Scribe_Defs.Look(ref PawnKind, nameof(PawnKind));
                Scribe_Values.Look(ref Days, nameof(Days), 15f);
                Scribe_Values.Look(ref Repeat, nameof(Repeat), true);
                Scribe_Values.Look(ref MaxColonists, nameof(MaxColonists), 0);
                Scribe_Values.Look(ref ArriveMethod, nameof(ArriveMethod), PlayerPawnsArriveMethod.DropPods);
                DaysBuffer = Days.ToString();
                MaxColonistsBuffer = MaxColonists.ToString();
            }
        }
    }
}
