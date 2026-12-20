using RimWorld;
using Rokk.Playwright.Components.Origins;
using Rokk.Playwright.Composer;
using Rokk.Playwright.ScenParts;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Boons
{
    public class ExtraImplantsBoon : BoonComponent
    {
        public override string Id => "Boons.ExtraImplants";

        public List<ExtraImplantEntry> Implants = new List<ExtraImplantEntry>();

        private IEnumerable<HediffDef> PossibleHediffs()
        {
            return DefDatabase<HediffDef>.AllDefs
                .Where(hediffDef => hediffDef.countsAsAddedPartOrImplant);
        }

        private static List<BodyPartDef> GetBodyPartsForHediff(HediffDef hediff)
        {
            var list = new List<BodyPartDef>();
            if (hediff == null)
            {
                return list;
            }

            RecipeDef recipe = DefDatabase<RecipeDef>.AllDefsListForReading
                .FirstOrDefault(r => r.addsHediff == hediff);
            if (recipe == null)
            {
                return list;
            }

            return recipe.appliedOnFixedBodyParts ?? list;
        }

        /// <summary>
        /// The body part an implant should go on: <paramref name="current"/> if the hediff can still be installed there,
        /// otherwise the first body part it can be installed on. Null if the hediff isn't installed on a specific body part.
        /// </summary>
        /// <remarks>
        /// A forced implant without a body part, for a hediff that needs one, is considered broken by the game and gets deleted when the scenario is loaded.
        /// </remarks>
        public static BodyPartDef GetValidBodyPart(HediffDef hediff, BodyPartDef current)
        {
            return GetValidBodyPart(GetBodyPartsForHediff(hediff), current);
        }

        private static BodyPartDef GetValidBodyPart(List<BodyPartDef> allowedBodyParts, BodyPartDef current)
        {
            if (current != null && allowedBodyParts.Contains(current))
            {
                return current;
            }
            return allowedBodyParts.FirstOrDefault();
        }

        private bool HasRightSide(BodyPartDef bodyPart)
        {
            if (bodyPart == null)
            {
                return false;
            }

            if (bodyPart.IsMirroredPart)
            {
                return true;
            }

            if (bodyPart.defName == "Hand" || bodyPart.defName == "Leg" || bodyPart.defName == "Eye" || bodyPart.defName == "Ear" || bodyPart.defName == "Lung" || bodyPart.defName == "Kidney" || bodyPart.defName == "Breast" || bodyPart.defName == "Boob") // Lol
            {
                return true;
            }

            return false;
        }

        protected override void DoSettingsContents(Listing_AutoFitVertical boonContentListing, OriginComponent origin)
        {
            if (boonContentListing.ButtonText("Playwright.Components.Boons.ExtraImplants.Add".Translate()))
            {
                Implants.Add(new ExtraImplantEntry());
                SoundUtils.PlayAdd();
            }

            DoImplantsContents(boonContentListing);
        }

        private void DoImplantsContents(Listing_AutoFitVertical boonContentListing)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            foreach (ExtraImplantEntry implant in Implants.ToList())
            {
                Rect rect = boonContentListing.GetRect(35f);
                // UI divided into (Hediff) (BodyPart) (Side) each 30% wide, last 10% taken up by (DeleteButton)
                float colWidth = rect.width * 0.3f;

                // Hediff
                Rect hediffRect = new Rect(rect);
                hediffRect.width = colWidth;
                if (Widgets.ButtonText(hediffRect, implant.HediffLabel))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (HediffDef hediffDef in PossibleHediffs())
                    {
                        // Add icon based on whatever is removed if uninstalled, should basically always be accurate.
                        // In practice, this is surprisingly unhelpful as most bionics have a generic box icon.
                        // Still helpful I guess, probably better with dedicated mods that change icons.
                        if (hediffDef.spawnThingOnRemoved != null)
                        {
                            options.Add(new FloatMenuOption(hediffDef.LabelCap, () => implant.SetHediff(hediffDef), hediffDef.spawnThingOnRemoved.uiIcon, hediffDef.spawnThingOnRemoved.uiIconColor));
                        }
                        else
                        {
                            options.Add(new FloatMenuOption(hediffDef.LabelCap, () => implant.SetHediff(hediffDef)));
                        }
                    }
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(options);
                }

                // Bodypart (only if the Hediff supports it)
                var bodyParts = GetBodyPartsForHediff(implant.Hediff);
                // Never leave the implant without a valid body part, the scenario part would be broken otherwise
                implant.BodyPart = GetValidBodyPart(bodyParts, implant.BodyPart);
                if (bodyParts.Count > 1)
                {
                    Rect bodyPartRect = new Rect(rect);
                    bodyPartRect.width = colWidth;
                    bodyPartRect.x += colWidth;
                    if (Widgets.ButtonText(bodyPartRect, implant.BodyPartLabel))
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (BodyPartDef bodyPartDef in GetBodyPartsForHediff(implant.Hediff))
                        {
                            options.Add(new FloatMenuOption(bodyPartDef.LabelCap, () => implant.BodyPart = bodyPartDef));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }

                // Side (only if the Bodypart is mirrored)
                if (HasRightSide(implant.BodyPart))
                {
                    Rect sideRect = new Rect(rect);
                    sideRect.width = colWidth;
                    sideRect.x += colWidth * 2;
                    if (Widgets.ButtonText(sideRect, implant.SideLabel))
                    {
                        var options = new List<FloatMenuOption>()
                        {
                            new FloatMenuOption("Playwright.Components.Boons.ExtraImplants.Side.Left".Translate(), () => implant.Side = ExtraImplantEntry.ImplantSide.Left),
                            new FloatMenuOption("Playwright.Components.Boons.ExtraImplants.Side.Right".Translate(), () => implant.Side = ExtraImplantEntry.ImplantSide.Right),
                            new FloatMenuOption("Playwright.Components.Boons.ExtraImplants.Side.Both".Translate(), () => implant.Side = ExtraImplantEntry.ImplantSide.Both),
                            new FloatMenuOption("Playwright.Components.Boons.ExtraImplants.Side.Random".Translate(), () => implant.Side = ExtraImplantEntry.ImplantSide.Random)
                        };
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }
                else
                {
                    implant.Side = ExtraImplantEntry.ImplantSide.Left;
                }

                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.1f,
                    x = rect.x + colWidth * 3
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    Implants.Remove(implant);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            foreach (ExtraImplantEntry implant in Implants)
            {
                if (implant.Hediff == null)
                {
                    Log.WarningOnce("[Playwright] Extra implants boon: hediff was null", 595002);
                    continue;
                }

                BodyPartDef bodyPart = GetValidBodyPart(implant.Hediff, implant.BodyPart);
                switch (implant.Side)
                {
                    case ExtraImplantEntry.ImplantSide.Left:
                        scenarioParts.Add(ScenPartUtils.MakeForcedImplantPart(implant.Hediff, 1f, PawnGenerationContext.PlayerStarter, bodyPart, ForcedImplant.ImplantSide.Left));
                        break;
                    case ExtraImplantEntry.ImplantSide.Right:
                        scenarioParts.Add(ScenPartUtils.MakeForcedImplantPart(implant.Hediff, 1f, PawnGenerationContext.PlayerStarter, bodyPart, ForcedImplant.ImplantSide.Right));
                        break;
                    case ExtraImplantEntry.ImplantSide.Random:
                        scenarioParts.Add(ScenPartUtils.MakeForcedImplantPart(implant.Hediff, 1f, PawnGenerationContext.PlayerStarter, bodyPart, ForcedImplant.ImplantSide.Random));
                        break;
                    case ExtraImplantEntry.ImplantSide.Both:
                        scenarioParts.Add(ScenPartUtils.MakeForcedImplantPart(implant.Hediff, 1f, PawnGenerationContext.PlayerStarter, bodyPart, ForcedImplant.ImplantSide.Left));
                        scenarioParts.Add(ScenPartUtils.MakeForcedImplantPart(implant.Hediff, 1f, PawnGenerationContext.PlayerStarter, bodyPart, ForcedImplant.ImplantSide.Right));
                        break;
                }
            }
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaimEntries(this, Implants, context.RemainingOfDef<ForcedImplant>(DefOfs.ScenPartDefOf.Playwright_ForcedImplant), part =>
            {
                if (part.Hediff == null)
                {
                    return null;
                }

                ExtraImplantEntry.ImplantSide side;
                switch (part.Side)
                {
                    case ForcedImplant.ImplantSide.Left:
                        side = ExtraImplantEntry.ImplantSide.Left;
                        break;
                    case ForcedImplant.ImplantSide.Right:
                        side = ExtraImplantEntry.ImplantSide.Right;
                        break;
                    case ForcedImplant.ImplantSide.Random:
                        side = ExtraImplantEntry.ImplantSide.Random;
                        break;
                    default:
                        return null;
                }

                return new ExtraImplantEntry()
                {
                    Hediff = part.Hediff,
                    BodyPart = part.BodyPart,
                    Side = side
                };
            });
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref Implants, nameof(Implants), LookMode.Deep);
        }

        public class ExtraImplantEntry : IExposable
        {
            public HediffDef Hediff;
            public BodyPartDef BodyPart;
            public ImplantSide Side;

            public string HediffLabel => Hediff != null ? Hediff.LabelCap.ToString() : "Playwright.Components.Boons.ExtraImplants.SelectHediff".Translate().ToString();
            public string BodyPartLabel => BodyPart != null ? BodyPart.LabelCap.ToString() : "Playwright.Components.Boons.ExtraImplants.SelectBodyPart".Translate().ToString();
            public string SideLabel => $"Playwright.Components.Boons.ExtraImplants.Side.{Side}".Translate();

            /// <summary>
            /// Changes the hediff, keeping the current body part if the new hediff can be installed there too, otherwise picking the first valid one.
            /// </summary>
            public void SetHediff(HediffDef hediff)
            {
                Hediff = hediff;
                BodyPart = GetValidBodyPart(hediff, BodyPart);
            }

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Hediff, nameof(Hediff));
                Scribe_Defs.Look(ref BodyPart, nameof(BodyPart));
                Scribe_Values.Look(ref Side, nameof(Side));

                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    BodyPart = GetValidBodyPart(Hediff, BodyPart);
                }
            }

            public enum ImplantSide
            {
                Left = 0,
                Right = 1,
                Random = 2,
                Both = 3
            }
        }
    }
}
