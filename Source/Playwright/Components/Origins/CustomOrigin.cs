using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Components.Boons;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Extensions;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.Components.Origins
{
    /// <summary>
    /// Customizable origin.
    /// </summary>
    public class CustomOrigin : OriginComponent
    {
        public override string Id => "Origins.Custom";
        public override string SummaryTranslated => "";
        public override ScenarioDef BasedOnScenario => DefOfs.ScenarioDefOf.Playwright_BlankScenario;

        public FactionDef Faction = RimWorld.FactionDefOf.PlayerColony;
        public PlayerPawnsArriveMethod ArriveMethod = PlayerPawnsArriveMethod.DropPods;
        public override PlayerPawnsArriveMethod? EffectiveArrivalMethod => ArriveMethod;
        public string FactionLabel => Faction != null ? Faction.LabelCap.ToString() : "-";

        public int PawnChoiceCount = 8;
        private string PawnChoiceCountBuffer = "8";

        public ConfigPageType ConfigPage = ConfigPageType.Default;

        // Default config page
        public int PawnCount = 3;
        private string PawnCountBuffer = "3";

        // Xenotypes config page
        public List<XenotypeCount> PawnXenotypeCounts = new List<XenotypeCount>()
        {
            new XenotypeCount()
            {
                xenotype = XenotypeDefOf.Baseliner,
                count = 3,
                countBuffer = "3",
                requiredAtStart = false
            }
        };

        // Pawnkinds config page
        public List<PawnKindCount> PawnKindCounts = new List<PawnKindCount>()
        {
            new PawnKindCount()
            {
                kindDef = PawnKindDefOf.Colonist,
                count = 3,
                countBuffer = "3",
                requiredAtStart = false
            }
        };

        // Mutants config page
        public List<MutantCount> PawnMutantCounts = new List<MutantCount>()
        {
            new MutantCount()
            {
                mutant = null,
                count = 3,
                countBuffer = "3",
                requiredAtStart = false
            }
        };

        // Starting/Scattered Nearby/Scattered Anywhere things
        public List<ExtraItemEntry> StartingThings = new List<ExtraItemEntry>();
        public List<ExtraItemEntry> ScatteredNearbyThings = new List<ExtraItemEntry>();
        public List<ExtraItemEntry> ScatteredAnywhereThings = new List<ExtraItemEntry>();

        // Starting animals (pets)
        public List<StartingAnimalEntry> StartingAnimals = new List<StartingAnimalEntry>();

        private static readonly FieldInfo SurfaceLayerField = AccessTools.Field(typeof(Scenario), "surfaceLayer");

        /// <summary>
        /// The surface layer to start on, if an imported scenario uses different planet layers than the default ones.
        /// Null means the default planet layers are used. Set together with <see cref="PlanetLayers"/>.
        /// </summary>
        public ScenPart_PlanetLayer SurfaceLayer;
        /// <summary>
        /// The other planet layers (such as orbit) of an imported scenario. Only used if <see cref="SurfaceLayer"/> is set.
        /// </summary>
        public List<ScenPart_PlanetLayer> PlanetLayers;

        /// <summary>
        /// A starting pawns config page from an imported scenario that this origin can't edit (usually one from a mod).
        /// If set, it is used as-is instead of the config page from <see cref="ConfigPage"/>.
        /// </summary>
        public ScenPart_ConfigPage_ConfigureStartingPawnsBase ImportedConfigPage;

        private List<ConfigPageType> GetAllowedConfigPages()
        {
            var result = new List<ConfigPageType>()
            {
                ConfigPageType.Default
            };
            if (ModsConfig.BiotechActive)
            {
                result.Add(ConfigPageType.Xenotypes);
                result.Add(ConfigPageType.PawnKinds);
            }
            if (ModsConfig.AnomalyActive)
            {
                result.Add(ConfigPageType.Mutants);
            }
            return result;
        }

        /// <summary>
        /// Falls back to the default config page if the selected one requires a DLC that isn't active (anymore).
        /// This can happen when loading a playwright that was saved with a different set of DLCs.
        /// </summary>
        private void EnsureValidConfigPage()
        {
            if (!GetAllowedConfigPages().Contains(ConfigPage))
            {
                ConfigPage = ConfigPageType.Default;
            }
        }

        private IEnumerable<ThingDef> PossibleThingDefs()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(thingDef =>
                    (thingDef.category == ThingCategory.Item && thingDef.scatterableOnMapGen && !thingDef.destroyOnDrop)
                    || (thingDef.category == ThingCategory.Building && thingDef.Minifiable)
                    || thingDef.defName == "ShipChunk") // Specifically ship chunks are added by the default scenarios but can't be selected normally
                .OrderBy(thingDef => thingDef.label);
        }

        private IEnumerable<ThingDef> PossibleStuffForThing(ThingDef thing)
        {
            return GenStuff.AllowedStuffsFor(thing)
                .OrderBy(thingDef => thingDef.label);
        }

        private IEnumerable<FactionDef> PossiblePlayerFactions()
        {
            return FactionUtils.GetPlayerFactions();
        }

        private IEnumerable<PawnKindDef> PossiblePlayerPawnKinds()
        {
            return DefDatabase<PawnKindDef>.AllDefs
                .Where(kindDef => kindDef.RaceProps.Humanlike && kindDef.defaultFactionDef != null && kindDef.defaultFactionDef.isPlayer);
        }

        /// <summary>
        /// Pawn kinds of modded races are often just called "colonist", so include the race if the label doesn't mention it.
        /// </summary>
        private static string GetPawnKindLabel(PawnKindDef kindDef)
        {
            string label = kindDef.LabelCap;
            if (kindDef.race == ThingDefOf.Human || label.IndexOf(kindDef.race.label, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return label;
            }
            return $"{label} ({kindDef.race.LabelCap})";
        }

        private IEnumerable<MutantDef> PossiblePlayerMutants()
        {
            return DefDatabase<MutantDef>.AllDefs
                .Where(mutantDef => mutantDef.showInScenarioEditor);
        }

        private string GetMutantLabel(MutantDef mutantDef)
        {
            if (mutantDef == null)
            {
                return "None".Translate();
            }
            return mutantDef.LabelCap;
        }

        public override void DoSettingsContents(Listing_AutoFitVertical originContentListing)
        {
            base.DoSettingsContents(originContentListing);

            // Import from existing scenario button,
            // to make it easier to quickly set up an origin without filling in like 20 starting items manually
            if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.ImportFromScenario".Translate(), widthPct: 0.25f))
            {
                var options = new List<FloatMenuOption>();
                foreach (var scenarioDef in GetImportableScenarios())
                {
                    // TODO: temporary, will remove when Anomaly scenario has fixed a small XML error
                    if (scenarioDef.defName == "TheAnomaly")
                    {
                        options.Add(new FloatMenuOption(scenarioDef.LabelCap + " (temp. disabled due to a bug)", null));
                        continue;
                    }
                    options.Add(new FloatMenuOption(scenarioDef.LabelCap, () =>
                    {
                        ImportFromScenario(scenarioDef);
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            // Player faction selector
            if (originContentListing.ButtonTextLabeled("Playwright.Components.Origins.Custom.PlayerFaction".Translate(), FactionLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (FactionDef playerFaction in PossiblePlayerFactions())
                {
                    options.Add(new FloatMenuOption(playerFaction.LabelCap, () =>
                    {
                        Faction = playerFaction;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            // Arrival method selector
            if (originContentListing.ButtonTextLabeled("Playwright.Components.Origins.Custom.ArrivalMethod".Translate(), ArriveMethod.Translate()))
            {
                var options = new List<FloatMenuOption>();
                foreach (PlayerPawnsArriveMethod arriveMethod in Enum.GetValues(typeof(PlayerPawnsArriveMethod)))
                {
                    options.Add(new FloatMenuOption(arriveMethod.Translate(), () =>
                    {
                        ArriveMethod = arriveMethod;
                    }));
                }
                PlaywrightUtils.OpenFloatMenu(options);
                SoundUtils.PlayClick();
            }

            // Planet layers, only when an imported scenario brought its own
            if (SurfaceLayer != null)
            {
                string layerNames = string.Join(", ", new[] { SurfaceLayer }.Concat(PlanetLayers ?? new List<ScenPart_PlanetLayer>())
                    .Select(layer => layer.layer?.LabelCap.ToString() ?? layer.tag));
                originContentListing.Label("Playwright.Components.Origins.Custom.ImportedPlanetLayers".Translate(layerNames));
                if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.ResetPlanetLayers".Translate(), widthPct: 0.25f))
                {
                    SurfaceLayer = null;
                    PlanetLayers = null;
                    SoundUtils.PlayClick();
                }
            }

            // A config page from an imported scenario that can't be edited here replaces all of the config page settings
            if (ImportedConfigPage != null)
            {
                originContentListing.Label("Playwright.Components.Origins.Custom.ImportedConfigPage".Translate(ImportedConfigPage.Label));
                if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.ResetConfigPage".Translate(), widthPct: 0.25f))
                {
                    ImportedConfigPage = null;
                    SoundUtils.PlayClick();
                }
                originContentListing.GapLine();
            }
            else
            {
                DoConfigPageSettings(originContentListing);
            }

            // Do lists of things started with/scattered nearby/scattered anywhere
            originContentListing.Label("Playwright.Components.Origins.Custom.StartingThings".Translate());
            DoItems(originContentListing, StartingThings, "Playwright.Components.Origins.Custom.AddStartingThing");
            originContentListing.GapLine();
            originContentListing.Label("Playwright.Components.Origins.Custom.ScatteredNearbyThings".Translate());
            DoItems(originContentListing, ScatteredNearbyThings, "Playwright.Components.Origins.Custom.AddScatteredNearbyThing");
            originContentListing.GapLine();
            originContentListing.Label("Playwright.Components.Origins.Custom.ScatteredAnywhereThings".Translate());
            DoItems(originContentListing, ScatteredAnywhereThings, "Playwright.Components.Origins.Custom.AddScatteredAnywhereThings");
            originContentListing.GapLine();
            originContentListing.Label("Playwright.Components.Origins.Custom.StartingAnimals".Translate());
            DoAnimals(originContentListing);
        }

        private void DoAnimals(Listing_AutoFitVertical originContentListing)
        {
            if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.AddStartingAnimal".Translate()))
            {
                StartingAnimals.Add(new StartingAnimalEntry());
                SoundUtils.PlayAdd();
            }

            foreach (StartingAnimalEntry animal in StartingAnimals.ToList())
            {
                Rect rect = originContentListing.GetRect(35f);
                // Same layout as the items: Count (Animal) (Bond chance) each 24% wide, then 24% empty, last 4% taken up by (DeleteButton)
                float colWidth = rect.width * 0.24f;

                // Count
                Rect countRect = new Rect(rect)
                {
                    width = colWidth
                };
                Widgets.TextFieldNumericLabeled(countRect, "Playwright.Components.Boons.ExtraItems.Count".Translate(), ref animal.Count, ref animal.CountBuffer, 1);

                // Animal
                Rect animalRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth
                };
                if (Widgets.ButtonText(animalRect, animal.AnimalLabel))
                {
                    var options = new List<FloatMenuOption>()
                    {
                        new FloatMenuOption("RandomPet".Translate().CapitalizeFirst(), () => animal.Animal = null)
                    };
                    foreach (PawnKindDef animalDef in ExtraAnimalsBoon.PossibleAnimals())
                    {
                        options.Add(new FloatMenuOption(animalDef.LabelCap, () => animal.Animal = animalDef, animalDef.race.uiIcon, animalDef.race.uiIconColor));
                    }
                    SoundUtils.PlayClick();
                    PlaywrightUtils.OpenFloatMenu(options);
                }

                // Chance to be bonded to one of the colonists
                Rect bondRect = new Rect(rect)
                {
                    width = colWidth,
                    x = rect.x + colWidth * 2
                };
                Rect bondLabelRect = new Rect(bondRect)
                {
                    width = bondRect.width * 0.5f
                };
                Rect bondFieldRect = new Rect(bondRect)
                {
                    width = bondRect.width * 0.5f,
                    x = bondRect.x + bondRect.width * 0.5f
                };
                Widgets.Label(PlaywrightDrawHelper.GetVerticallyCenteredLabelRect(bondLabelRect, "Playwright.Components.Origins.Custom.BondChance".Translate()), "Playwright.Components.Origins.Custom.BondChance".Translate());
                Widgets.TextFieldPercent(bondFieldRect, ref animal.BondChance, ref animal.BondChanceBuffer, 0f, 1f);
                TooltipHandler.TipRegion(bondRect, "Playwright.Components.Origins.Custom.BondChance.Help".Translate());

                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.04f,
                    x = rect.x + colWidth * 4
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
                {
                    StartingAnimals.Remove(animal);
                    SoundUtils.PlayRemove();
                }
            }
        }

        private void DoConfigPageSettings(Listing_AutoFitVertical originContentListing)
        {
            // Configpage selector
            EnsureValidConfigPage();
            var configPages = GetAllowedConfigPages();
            if (configPages.Count > 1)
            {
                if (originContentListing.ButtonTextLabeled("Playwright.Components.Origins.Custom.ConfigPage".Translate(), ConfigPage.Translate()))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (ConfigPageType configPageType in configPages)
                    {
                        options.Add(new FloatMenuOption(configPageType.Translate(), () =>
                        {
                            ConfigPage = configPageType;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
            }

            originContentListing.GapLine();

            // Render config page type specific settings
            switch (ConfigPage)
            {
                case ConfigPageType.Default:
                    DoDefaultConfigPage(originContentListing);
                    break;
                case ConfigPageType.Xenotypes:
                    DoXenotypesConfigPage(originContentListing);
                    break;
                case ConfigPageType.PawnKinds:
                    DoPawnKindsConfigPage(originContentListing);
                    break;
                case ConfigPageType.Mutants:
                    DoMutantsConfigPage(originContentListing);
                    break;
            }
        }

        private void DoDefaultConfigPage(Listing_AutoFitVertical originContentListing)
        {
            // Divided into "Choose, (3), out of, (8)"
            Rect rect = originContentListing.GetRect(35f);
            float colWidth = rect.width * 0.25f;

            // Choose
            Rect chooseRect = new Rect(rect)
            {
                width = colWidth
            };
            string chooseText = "Playwright.Components.Origins.Custom.Choose".Translate();
            Rect chooseRectCentered = PlaywrightDrawHelper.GetCenteredLabelRect(chooseRect, chooseText);
            Widgets.Label(chooseRectCentered, chooseText);
            // 3
            Rect pawnCountRect = new Rect(rect)
            {
                width = colWidth,
                x = rect.x + colWidth
            };
            Widgets.TextFieldNumeric(pawnCountRect, ref PawnCount, ref PawnCountBuffer, 1);
            // Out of
            Rect outOfRect = new Rect(rect)
            {
                width = colWidth,
                x = rect.x + colWidth * 2
            };
            string outOfText = "Playwright.Components.Origins.Custom.XOutOfY".Translate();
            Rect outOfRectCentered = PlaywrightDrawHelper.GetCenteredLabelRect(outOfRect, outOfText);
            Widgets.Label(outOfRectCentered, outOfText);
            // 8
            Rect pawnChoiceCountRect = new Rect(rect)
            {
                width = colWidth,
                x = rect.x + colWidth * 3
            };
            Widgets.TextFieldNumeric(pawnChoiceCountRect, ref PawnChoiceCount, ref PawnChoiceCountBuffer, 1);
        }

        private void DoXenotypesConfigPage(Listing_AutoFitVertical originContentListing)
        {
            if (!ModsConfig.BiotechActive)
            {
                return;
            }

            float oldWidth = originContentListing.ColumnWidth;
            originContentListing.ColumnWidth *= 0.8f;

            originContentListing.TextFieldNumericLabeled("Playwright.Components.Origins.Custom.Choices".Translate(), ref PawnChoiceCount, ref PawnChoiceCountBuffer, 1);
            if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.AddXenotypeCount".Translate()))
            {
                PawnXenotypeCounts.Add(new XenotypeCount()
                {
                    count = 1,
                    countBuffer = "1",
                    requiredAtStart = false,
                    xenotype = XenotypeDefOf.Baseliner
                });
                SoundUtils.PlayAdd();
            }

            foreach (XenotypeCount xenotypeCount in PawnXenotypeCounts.ToList())
            {
                originContentListing.TextFieldNumericLabeled("Playwright.Count".Translate(), ref xenotypeCount.count, ref xenotypeCount.countBuffer, 1, PawnChoiceCount);
                Rect deleteButtonRect = originContentListing.GetRect(0f);
                deleteButtonRect.height = 25f;
                if (originContentListing.ButtonText(xenotypeCount.xenotype.LabelCap, widthPct: 0.75f))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var xenotypeDef in DefDatabase<XenotypeDef>.AllDefsListForReading)
                    {
                        options.Add(new FloatMenuOption(xenotypeDef.LabelCap, () =>
                        {
                            xenotypeCount.xenotype = xenotypeDef;
                        }, xenotypeDef.Icon, Color.white));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                originContentListing.CheckboxLabeled("Required".Translate(), ref xenotypeCount.requiredAtStart, "Playwright.Components.Origins.Custom.RequiredAtStart.Help".Translate());

                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
                {
                    PawnXenotypeCounts.Remove(xenotypeCount);
                    SoundUtils.PlayRemove();
                }

                originContentListing.GapLine();
            }

            originContentListing.ColumnWidth = oldWidth;
        }

        private void DoPawnKindsConfigPage(Listing_AutoFitVertical originContentListing)
        {
            if (!ModsConfig.BiotechActive)
            {
                return;
            }

            float oldWidth = originContentListing.ColumnWidth;
            originContentListing.ColumnWidth *= 0.8f;

            originContentListing.TextFieldNumericLabeled("Playwright.Components.Origins.Custom.Choices".Translate(), ref PawnChoiceCount, ref PawnChoiceCountBuffer, 1);
            if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.AddPawnKindCount".Translate()))
            {
                PawnKindCounts.Add(new PawnKindCount()
                {
                    count = 1,
                    countBuffer = "1",
                    requiredAtStart = false,
                    kindDef = RimWorld.PawnKindDefOf.Colonist
                });
                SoundUtils.PlayAdd();
            }

            foreach (PawnKindCount pawnKindCount in PawnKindCounts.ToList())
            {
                originContentListing.TextFieldNumericLabeled("Playwright.Count".Translate(), ref pawnKindCount.count, ref pawnKindCount.countBuffer, 1, PawnChoiceCount);
                Rect deleteButtonRect = originContentListing.GetRect(0f);
                deleteButtonRect.height = 25f;
                if (originContentListing.ButtonText(GetPawnKindLabel(pawnKindCount.kindDef), widthPct: 0.75f))
                {
                    var options = new List<FloatMenuOption>();
                    foreach (var pawnKindDef in PossiblePlayerPawnKinds())
                    {
                        options.Add(new FloatMenuOption(GetPawnKindLabel(pawnKindDef), () =>
                        {
                            pawnKindCount.kindDef = pawnKindDef;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                originContentListing.CheckboxLabeled("Required".Translate(), ref pawnKindCount.requiredAtStart, "Playwright.Components.Origins.Custom.RequiredAtStart.Help".Translate());

                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
                {
                    PawnKindCounts.Remove(pawnKindCount);
                    SoundUtils.PlayRemove();
                }

                originContentListing.GapLine();
            }

            originContentListing.ColumnWidth = oldWidth;
        }

        private void DoMutantsConfigPage(Listing_AutoFitVertical originContentListing)
        {
            if (!ModsConfig.AnomalyActive)
            {
                return;
            }

            float oldWidth = originContentListing.ColumnWidth;
            originContentListing.ColumnWidth *= 0.8f;

            originContentListing.TextFieldNumericLabeled("Playwright.Components.Origins.Custom.Choices".Translate(), ref PawnChoiceCount, ref PawnChoiceCountBuffer, 1);
            if (originContentListing.ButtonText("Playwright.Components.Origins.Custom.AddMutantCount".Translate()))
            {
                PawnMutantCounts.Add(new MutantCount()
                {
                    count = 1,
                    countBuffer = "1",
                    requiredAtStart = false,
                    mutant = null
                });
                SoundUtils.PlayAdd();
            }

            foreach (MutantCount mutantCount in PawnMutantCounts.ToList())
            {
                originContentListing.TextFieldNumericLabeled("Playwright.Count".Translate(), ref mutantCount.count, ref mutantCount.countBuffer, 1, PawnChoiceCount);
                Rect deleteButtonRect = originContentListing.GetRect(0f);
                deleteButtonRect.height = 25f;
                if (originContentListing.ButtonText(GetMutantLabel(mutantCount.mutant), widthPct: 0.75f))
                {
                    var options = new List<FloatMenuOption>()
                    {
                        new FloatMenuOption("None".Translate(), () =>
                        {
                            mutantCount.mutant = null;
                        })
                    };

                    foreach (var mutantDef in PossiblePlayerMutants())
                    {
                        options.Add(new FloatMenuOption(mutantDef.LabelCap, () =>
                        {
                            mutantCount.mutant = mutantDef;
                        }));
                    }
                    PlaywrightUtils.OpenFloatMenu(options);
                    SoundUtils.PlayClick();
                }
                originContentListing.CheckboxLabeled("Required".Translate(), ref mutantCount.requiredAtStart, "Playwright.Components.Origins.Custom.RequiredAtStart.Help".Translate());

                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, TextureUtils.DeleteButtonTex, 0f, 0.4f))
                {
                    PawnMutantCounts.Remove(mutantCount);
                    SoundUtils.PlayRemove();
                }

                originContentListing.GapLine();
            }

            originContentListing.ColumnWidth = oldWidth;
        }

        private void DoItems(Listing_AutoFitVertical originContentListing, List<ExtraItemEntry> items, string addKey)
        {
            // Lots of stuff taken from ScenPart_ThingCount
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            if (originContentListing.ButtonText(addKey.Translate()))
            {
                items.Add(new ExtraItemEntry());
                SoundUtils.PlayAdd();
            }

            foreach (ExtraItemEntry item in items.ToList())
            {
                Rect rect = originContentListing.GetRect(35f);
                // UI divided into Count (Thing) (Stuff) (Quality) each 24% wide, last 4% taken up by (DeleteButton)
                float colWidth = rect.width * 0.24f;

                // Count
                Rect countRect = new Rect(rect);
                countRect.width = colWidth;
                Widgets.TextFieldNumericLabeled(countRect, "Playwright.Components.Boons.ExtraItems.Count".Translate(), ref item.Count, ref item.CountBuffer, 1);

                // Thing
                Rect thingRect = new Rect(rect);
                thingRect.width = colWidth;
                thingRect.x += colWidth;
                if (Widgets.ButtonText(thingRect, item.ThingLabel))
                {
                    if (Core.Settings.CategorizeItemSelectors)
                    {
                        List<FloatMenuOption> options = CategorizedThingUtils.GetItemCategoryOptions((thingDef) => item.SetThing(thingDef));
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                    else
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef thingDef in PossibleThingDefs())
                        {
                            options.Add(new FloatMenuOption(thingDef.LabelCap, () => item.SetThing(thingDef), thingDef.uiIcon, thingDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }

                // Stuff (only if the Thing supports it)
                if (item.Thing?.MadeFromStuff == true)
                {
                    Rect stuffRect = new Rect(rect);
                    stuffRect.width = colWidth;
                    stuffRect.x += colWidth * 2;
                    if (Widgets.ButtonText(stuffRect, item.StuffLabel))
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (ThingDef stuffThingDef in PossibleStuffForThing(item.Thing))
                        {
                            options.Add(new FloatMenuOption(stuffThingDef.LabelCap, () => item.Stuff = stuffThingDef, stuffThingDef.uiIcon, stuffThingDef.uiIconColor));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }
                else
                {
                    item.Stuff = null;
                }

                // Quality (only if the Thing supports it)
                if (item.Thing?.HasComp(typeof(CompQuality)) == true)
                {
                    Rect qualityRect = new Rect(rect);
                    qualityRect.width = colWidth;
                    qualityRect.x += colWidth * 3;
                    if (Widgets.ButtonText(qualityRect, item.QualityLabel))
                    {
                        var options = new List<FloatMenuOption>()
                        {
                            new FloatMenuOption("Default".Translate().CapitalizeFirst(), () => item.Quality = null)
                        };
                        foreach (QualityCategory qualityCategory in QualityUtility.AllQualityCategories)
                        {
                            options.Add(new FloatMenuOption(qualityCategory.GetLabel().CapitalizeFirst(), () => item.Quality = qualityCategory));
                        }
                        SoundUtils.PlayClick();
                        PlaywrightUtils.OpenFloatMenu(options);
                    }
                }
                else
                {
                    item.Quality = null;
                }

                // Delete button
                Rect deleteButtonRect = new Rect(rect)
                {
                    width = rect.width * 0.04f,
                    x = rect.x + colWidth * 4
                };
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    items.Remove(item);
                    SoundUtils.PlayRemove();
                }
            }
        }

        public override void DoAdditionalContents(Listing_AutoFitVertical originContentListing)
        {
            // Nothing, since we can show the tech level by the faction instead.
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            // Set config page
            EnsureValidConfigPage();
            ScenPart_ConfigPage_ConfigureStartingPawnsBase configPagePart;
            if (ImportedConfigPage != null)
            {
                configPagePart = (ScenPart_ConfigPage_ConfigureStartingPawnsBase)(ScribeUtils.DeepCopy((ScenPart)ImportedConfigPage) ?? ImportedConfigPage.CopyForEditing());
            }
            else if (ConfigPage == ConfigPageType.Xenotypes)
            {
                configPagePart = ScenPartUtils.MakeConfigureStartingPawnsXenotypesPart(PawnXenotypeCounts, PawnChoiceCount);
            }
            else if (ConfigPage == ConfigPageType.PawnKinds)
            {
                configPagePart = ScenPartUtils.MakeConfigureStartingPawnsKindDefsPart(PawnKindCounts, PawnChoiceCount);
            }
            else if (ConfigPage == ConfigPageType.Mutants)
            {
                configPagePart = ScenPartUtils.MakeConfigureStartingPawnsMutantsPart(PawnMutantCounts, PawnChoiceCount);
            }
            else
            {
                configPagePart = ScenPartUtils.MakeConfigureStartingPawnsPart(PawnCount, PawnChoiceCount);
            }
            scenarioParts.Add(configPagePart);

            // Player faction is an internal field, not in the list of parts
            FieldInfo playerFactionInfo = AccessTools.Field(typeof(Scenario), "playerFaction");
            playerFactionInfo.SetValue(scenario, ScenPartUtils.MakePlayerFactionPart(Faction));

            // Set arrival method
            scenarioParts.Add(ScenPartUtils.MakePlayerPawnsArriveMethodPart(ArriveMethod));

            // Planet layers from an imported scenario replace the default ones
            if (SurfaceLayer != null)
            {
                SurfaceLayerField.SetValue(scenario, (ScenPart_PlanetLayer)SurfaceLayer.CopyForEditing());
                scenarioParts.RemoveAll(part => part is ScenPart_PlanetLayer);
                foreach (ScenPart_PlanetLayer planetLayer in PlanetLayers ?? new List<ScenPart_PlanetLayer>())
                {
                    scenarioParts.Add(ScribeUtils.DeepCopy(planetLayer) ?? planetLayer.CopyForEditing());
                }
            }

            // Add starting things. Entries where no thing was picked yet are skipped, the game would consider those parts broken.
            foreach (var startingThing in StartingThings.Where(t => t.Thing != null))
            {
                scenarioParts.Add(ScenPartUtils.MakeStartingThingDefinedPart(startingThing.Thing, ScenPartUtils.GetValidStuffFor(startingThing.Thing, startingThing.Stuff), startingThing.Count, startingThing.Quality));
            }
            // Add scattered nearby things
            foreach (var scatteredNearbyThing in ScatteredNearbyThings.Where(t => t.Thing != null))
            {
                scenarioParts.Add(ScenPartUtils.MakeScatterThingsNearPlayerPart(scatteredNearbyThing.Thing, ScenPartUtils.GetValidStuffFor(scatteredNearbyThing.Thing, scatteredNearbyThing.Stuff), scatteredNearbyThing.Count, scatteredNearbyThing.Quality, scatteredNearbyThing.AllowRoofed));
            }
            // Add scattered anywhere things
            foreach (var scatteredAnywhereThing in ScatteredAnywhereThings.Where(t => t.Thing != null))
            {
                scenarioParts.Add(ScenPartUtils.MakeScatterThingsAnywherePart(scatteredAnywhereThing.Thing, ScenPartUtils.GetValidStuffFor(scatteredAnywhereThing.Thing, scatteredAnywhereThing.Stuff), scatteredAnywhereThing.Count, scatteredAnywhereThing.Quality, scatteredAnywhereThing.AllowRoofed));
            }
            // Add starting animals (a null animal is a random pet)
            foreach (var startingAnimal in StartingAnimals)
            {
                scenarioParts.Add(ScenPartUtils.MakeStartingAnimalPart(startingAnimal.Animal, startingAnimal.Count, startingAnimal.BondChance));
            }
        }

        protected virtual IEnumerable<ScenarioDef> GetImportableScenarios()
        {
            return DefDatabase<ScenarioDef>.AllDefsListForReading
                    .Where(def => def.scenario.showInUI);
        }

        /// <summary>
        /// Used by the "Import from scenario" button: copies the starting setup and items of a scenario into this origin.
        /// </summary>
        protected virtual void ImportFromScenario(ScenarioDef scenarioDef)
        {
            var context = new ScenarioImportContext(scenarioDef.scenario, new PlaywrightStructure() { Origin = this });
            ImportStructure(context);
            ImportItems(context);
        }

        /// <summary>
        /// Takes the player faction, planet layers, starting pawns config page and arrival method from a scenario that is being imported.
        /// </summary>
        public virtual void ImportStructure(ScenarioImportContext context)
        {
            // Player faction (an internal field on the scenario, not in the list of parts)
            ScenPart_PlayerFaction playerFactionPart = context.RemainingParts.OfType<ScenPart_PlayerFaction>().FirstOrDefault();
            if (playerFactionPart != null)
            {
                FieldInfo factionDefInfo = AccessTools.Field(typeof(ScenPart_PlayerFaction), "factionDef");
                FactionDef faction = factionDefInfo.GetValue(playerFactionPart) as FactionDef;
                if (faction != null)
                {
                    this.Faction = faction;
                }
                context.Consume(playerFactionPart);
            }

            ImportPlanetLayers(context);

            // Config page
            ImportedConfigPage = null;
            ScenPart_ConfigPage_ConfigureStartingPawnsBase configPage = ScenPartUtils.GetConfigureStartingPawnsPart(context.RemainingParts);
            if (configPage != null)
            {
                bool imported = true;
                // Exact type checks: the base type check in GetConfigureStartingPawnsPart can also find config pages from mods, those stay custom parts
                if (configPage.GetType() == typeof(ScenPart_ConfigPage_ConfigureStartingPawns))
                {
                    var configPagePawns = (ScenPart_ConfigPage_ConfigureStartingPawns)configPage;
                    ConfigPage = ConfigPageType.Default;
                    PawnCount = configPagePawns.pawnCount;
                    PawnCountBuffer = PawnCount.ToString();
                }
                else if (configPage.GetType() == typeof(ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes))
                {
                    var configPageXenotypes = (ScenPart_ConfigPage_ConfigureStartingPawns_Xenotypes)configPage;
                    ConfigPage = ConfigPageType.Xenotypes;
                    PawnXenotypeCounts = ScenPartUtils.CopyXenotypeCounts(configPageXenotypes.xenotypeCounts);
                }
                else if (configPage.GetType() == typeof(ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs))
                {
                    var configPageKindDefs = (ScenPart_ConfigPage_ConfigureStartingPawns_KindDefs)configPage;
                    ConfigPage = ConfigPageType.PawnKinds;
                    PawnKindCounts = ScenPartUtils.CopyPawnKindCounts(configPageKindDefs.kindCounts);
                }
                else if (configPage.GetType() == typeof(ScenPart_ConfigPage_ConfigureStartingPawns_Mutants))
                {
                    var configPageMutants = (ScenPart_ConfigPage_ConfigureStartingPawns_Mutants)configPage;
                    ConfigPage = ConfigPageType.Mutants;
                    PawnMutantCounts = ScenPartUtils.CopyMutantCounts(configPageMutants.mutantCounts);
                }
                else
                {
                    // A config page this origin can't edit (usually from a mod): keep it as it is, instead of adding a second one
                    imported = false;
                    ImportedConfigPage = ScribeUtils.DeepCopy(configPage);
                    if (ImportedConfigPage != null)
                    {
                        context.AddNote("Playwright.Import.Note.UnknownConfigPage".Translate(configPage.Label));
                        context.Consume(configPage);
                    }
                }

                if (imported)
                {
                    PawnChoiceCount = configPage.pawnChoiceCount;
                    PawnChoiceCountBuffer = PawnChoiceCount.ToString();
                    EnsureValidConfigPage();
                    context.Consume(configPage);
                }
            }

            // Arrival method
            ScenPart_PlayerPawnsArriveMethod arriveMethod = context.RemainingOfDef<ScenPart_PlayerPawnsArriveMethod>(RimWorld.ScenPartDefOf.PlayerPawnsArriveMethod).FirstOrDefault();
            if (arriveMethod != null)
            {
                FieldInfo arrivalMethodInfo = AccessTools.Field(typeof(ScenPart_PlayerPawnsArriveMethod), "method");
                this.ArriveMethod = (PlayerPawnsArriveMethod)arrivalMethodInfo.GetValue(arriveMethod);
                context.Consume(arriveMethod);
            }

            context.InvalidateOriginScenario();
        }

        /// <summary>
        /// Takes over the scenario's planet layers, if they differ from the default ones.
        /// </summary>
        protected virtual void ImportPlanetLayers(ScenarioImportContext context)
        {
            List<ScenPart_PlanetLayer> layers = context.RemainingParts.OfType<ScenPart_PlanetLayer>().ToList();
            ScenPart_PlanetLayer surfaceLayer = (ScenPart_PlanetLayer)SurfaceLayerField.GetValue(context.Source);
            if (surfaceLayer == null || !layers.Contains(surfaceLayer))
            {
                // Nothing usable, keep the defaults. The other layers can't work without a surface layer, so they go too.
                SurfaceLayer = null;
                PlanetLayers = null;
                context.Consume(layers.Cast<ScenPart>());
                return;
            }

            List<ScenPart_PlanetLayer> defaultLayers = BasedOnScenario.scenario.AllParts.OfType<ScenPart_PlanetLayer>().ToList();
            if (ScenPartFingerprint.SameParts(layers.Cast<ScenPart>(), defaultLayers.Cast<ScenPart>()))
            {
                SurfaceLayer = null;
                PlanetLayers = null;
            }
            else
            {
                // Deep copies, the copied scenario's parts share their connection lists with the original scenario
                SurfaceLayer = ScribeUtils.DeepCopy(surfaceLayer);
                PlanetLayers = layers
                    .Where(layer => layer != surfaceLayer)
                    .Select(layer => ScribeUtils.DeepCopy(layer))
                    .Where(layer => layer != null)
                    .ToList();
                if (SurfaceLayer == null)
                {
                    // Couldn't be copied, fall back to the default layers
                    PlanetLayers = null;
                }
            }
            context.Consume(layers.Cast<ScenPart>());
        }

        /// <summary>
        /// Takes the starting, scattered nearby and scattered anywhere things from a scenario that is being imported.
        /// Only parts that this origin generates exactly the same are taken, others stay for custom parts.
        /// </summary>
        public virtual void ImportItems(ScenarioImportContext context)
        {
            StartingThings = ImportItemParts<ScenPart_StartingThing_Defined>(context, DefOfs.ScenPartDefOf.StartingThing_Defined,
                (thing, stuff, count, quality, allowRoofed) => ScenPartUtils.MakeStartingThingDefinedPart(thing, stuff, count, quality));
            ScatteredNearbyThings = ImportItemParts<ScenPart_ScatterThingsNearPlayerStart>(context, DefOfs.ScenPartDefOf.ScatterThingsNearPlayerStart,
                (thing, stuff, count, quality, allowRoofed) => ScenPartUtils.MakeScatterThingsNearPlayerPart(thing, stuff, count, quality, allowRoofed));
            ScatteredAnywhereThings = ImportItemParts<ScenPart_ScatterThingsAnywhere>(context, DefOfs.ScenPartDefOf.ScatterThingsAnywhere,
                (thing, stuff, count, quality, allowRoofed) => ScenPartUtils.MakeScatterThingsAnywherePart(thing, stuff, count, quality, allowRoofed));
            StartingAnimals = ImportAnimalParts(context);
            context.InvalidateOriginScenario();
        }

        private List<StartingAnimalEntry> ImportAnimalParts(ScenarioImportContext context)
        {
            FieldInfo animalKindInfo = AccessTools.Field(typeof(ScenPart_StartingAnimal), "animalKind");
            FieldInfo countInfo = AccessTools.Field(typeof(ScenPart_StartingAnimal), "count");
            FieldInfo bondChanceInfo = AccessTools.Field(typeof(ScenPart_StartingAnimal), "bondToRandomPlayerPawnChance");

            var result = new List<StartingAnimalEntry>();
            foreach (ScenPart_StartingAnimal part in context.RemainingOfDef<ScenPart_StartingAnimal>(DefOfs.ScenPartDefOf.StartingAnimal))
            {
                var entry = new StartingAnimalEntry()
                {
                    Animal = animalKindInfo.GetValue(part) as PawnKindDef,
                    Count = (int)countInfo.GetValue(part),
                    BondChance = (float)bondChanceInfo.GetValue(part)
                };
                entry.CountBuffer = entry.Count.ToString();
                entry.BondChanceBuffer = null;

                // Same as what MutateScenario generates for this entry
                ScenPart generated = ScenPartUtils.MakeStartingAnimalPart(entry.Animal, entry.Count, entry.BondChance);
                if (context.Fingerprint(part) != ScenPartFingerprint.Of(generated))
                {
                    continue;
                }

                result.Add(entry);
                context.Consume(part);
            }
            return result;
        }

        private List<ExtraItemEntry> ImportItemParts<T>(ScenarioImportContext context, ScenPartDef def, Func<ThingDef, ThingDef, int, QualityCategory?, bool, ScenPart> makePart)
            where T : ScenPart
        {
            FieldInfo thingDefInfo = AccessTools.Field(typeof(T), "thingDef");
            FieldInfo stuffInfo = AccessTools.Field(typeof(T), "stuff");
            FieldInfo qualityInfo = AccessTools.Field(typeof(T), "quality");
            FieldInfo countInfo = AccessTools.Field(typeof(T), "count");

            var result = new List<ExtraItemEntry>();
            foreach (T part in context.RemainingOfDef<T>(def))
            {
                ThingDef thingDef = (ThingDef)thingDefInfo.GetValue(part);
                if (thingDef == null)
                {
                    continue;
                }
                ThingDef stuff = (ThingDef)stuffInfo.GetValue(part);
                QualityCategory? quality = (QualityCategory?)qualityInfo.GetValue(part);
                int count = (int)countInfo.GetValue(part);
                bool allowRoofed = part is ScenPart_ScatterThings scatterPart && scatterPart.allowRoofed;

                // Same as what MutateScenario generates for this entry
                ScenPart generated = makePart(thingDef, ScenPartUtils.GetValidStuffFor(thingDef, stuff), count, quality, allowRoofed);
                if (context.Fingerprint(part) != ScenPartFingerprint.Of(generated))
                {
                    continue;
                }

                result.Add(new ExtraItemEntry()
                {
                    Count = count,
                    CountBuffer = count.ToString(),
                    Thing = thingDef,
                    Stuff = stuff,
                    Quality = quality,
                    AllowRoofed = allowRoofed
                });
                context.Consume(part);
            }
            return result;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref Faction, nameof(Faction));
            Scribe_Values.Look(ref ArriveMethod, nameof(ArriveMethod), PlayerPawnsArriveMethod.DropPods);
            Scribe_Values.Look(ref PawnChoiceCount, nameof(PawnChoiceCount), 8);
            Scribe_Values.Look(ref ConfigPage, nameof(ConfigPage), ConfigPageType.Default);
            Scribe_Values.Look(ref PawnCount, nameof(PawnCount), 3);
            Scribe_Collections.Look(ref PawnXenotypeCounts, nameof(PawnXenotypeCounts), LookMode.Deep);
            Scribe_Collections.Look(ref PawnKindCounts, nameof(PawnKindCounts), LookMode.Deep);
            Scribe_Collections.Look(ref PawnMutantCounts, nameof(PawnMutantCounts), LookMode.Deep);
            Scribe_Collections.Look(ref StartingThings, nameof(StartingThings), LookMode.Deep);
            Scribe_Collections.Look(ref ScatteredNearbyThings, nameof(ScatteredNearbyThings), LookMode.Deep);
            Scribe_Collections.Look(ref ScatteredAnywhereThings, nameof(ScatteredAnywhereThings), LookMode.Deep);
            Scribe_Collections.Look(ref StartingAnimals, nameof(StartingAnimals), LookMode.Deep);
            Scribe_Deep.Look(ref SurfaceLayer, nameof(SurfaceLayer));
            Scribe_Collections.Look(ref PlanetLayers, nameof(PlanetLayers), LookMode.Deep);
            Scribe_Deep.Look(ref ImportedConfigPage, nameof(ImportedConfigPage));

            PawnChoiceCountBuffer = PawnChoiceCount.ToString();
            PawnCountBuffer = PawnCount.ToString();

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Xenotypes and pawn kinds from mods (or DLCs) that are no longer loaded come back as null.
                // (A null mutant is valid, it means a regular colonist, so mutants are left alone.)
                PawnXenotypeCounts?.RemoveAll(x => x == null || x.xenotype == null);
                PawnKindCounts?.RemoveAll(x => x == null || x.kindDef == null);
                PawnMutantCounts?.RemoveAll(x => x == null);
                // Playwrights saved before starting animals existed won't have the list
                if (StartingAnimals == null)
                {
                    StartingAnimals = new List<StartingAnimalEntry>();
                }
                StartingAnimals.RemoveAll(x => x == null);

                EnsureValidConfigPage();

                // An imported config page from a mod that is no longer loaded: fall back to this origin's own config page
                if (ImportedConfigPage != null && (!ImportedConfigPage.Valid() || ImportedConfigPage.HasNullDefs()))
                {
                    Log.Warning("[Playwright] The starting pawns page of an imported scenario is missing content from mods that are no longer loaded, using the Custom origin's own starting pawns page instead.");
                    ImportedConfigPage = null;
                }

                // Planet layers from a mod that is no longer loaded: fall back to the default layers
                if (SurfaceLayer != null && (SurfaceLayer.HasNullDefs() || PlanetLayers == null || PlanetLayers.Any(layer => layer == null || layer.HasNullDefs())))
                {
                    Log.Warning("[Playwright] The planet layers of an imported scenario are missing content from mods that are no longer loaded, using the default planet layers instead.");
                    SurfaceLayer = null;
                    PlanetLayers = null;
                }
            }
        }

        public enum ConfigPageType
        {
            Default,
            Xenotypes,
            PawnKinds,
            Mutants
        }

        public class StartingAnimalEntry : IExposable
        {
            /// <summary>
            /// The animal to start with. Null means a random pet.
            /// </summary>
            public PawnKindDef Animal;
            /// <summary>
            /// If constructing an instance of this manually, set <see cref="CountBuffer"/> to <see cref="Count"/>.ToString() for the editor to work properly.
            /// </summary>
            public int Count = 1;
            public string CountBuffer = "1";
            /// <summary>
            /// Chance (0-1) for each animal to be bonded to a random starting colonist.
            /// </summary>
            public float BondChance = 1f;
            public string BondChanceBuffer;

            public string AnimalLabel => Animal != null ? Animal.LabelCap.ToString() : "RandomPet".Translate().CapitalizeFirst().ToString();

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Animal, nameof(Animal));
                Scribe_Values.Look(ref Count, nameof(Count), 1);
                Scribe_Values.Look(ref BondChance, nameof(BondChance), 1f);
                CountBuffer = Count.ToString();
                BondChanceBuffer = null;
            }
        }

        public class ExtraItemEntry : IExposable
        {
            public ThingDef Thing;
            public ThingDef Stuff;
            public QualityCategory? Quality;
            /// <summary>
            /// If constructing an instance of this manually, set <see cref="CountBuffer"/> to <see cref="Count"/>.ToString() for the editor to work properly.
            /// </summary>
            public int Count = 1;
            /// <summary>
            /// If constructing an instance of this manually, set this to <see cref="Count"/>.ToString() for the editor to work properly.
            /// </summary>
            public string CountBuffer = "1";
            /// <summary>
            /// Only for scattered things: whether they may be placed under a roof.
            /// Not shown in the editor, it's only set when a scenario is imported, to keep its things exactly the same.
            /// </summary>
            public bool AllowRoofed = false;

            public string ThingLabel => Thing != null ? Thing.LabelCap.ToString() : "Playwright.Components.Boons.ExtraItems.SelectThing".Translate().ToString();
            public string StuffLabel => Stuff != null ? Stuff.LabelCap.ToString() : "Playwright.Components.Boons.ExtraItems.SelectStuff".Translate().ToString();
            public string QualityLabel => Quality != null ? Quality.Value.GetLabel().CapitalizeFirst() : "Default".Translate().CapitalizeFirst().ToString();

            /// <summary>
            /// Changes the thing, keeping the current stuff if the new thing can still be made from it, otherwise picking a default stuff.
            /// </summary>
            public void SetThing(ThingDef thing)
            {
                Thing = thing;
                Stuff = ScenPartUtils.GetValidStuffFor(thing, Stuff);
            }

            public void ExposeData()
            {
                Scribe_Defs.Look(ref Thing, nameof(Thing));
                Scribe_Defs.Look(ref Stuff, nameof(Stuff));
                Scribe_Values.Look(ref Quality, nameof(Quality));
                Scribe_Values.Look(ref Count, nameof(Count));
                Scribe_Values.Look(ref AllowRoofed, nameof(AllowRoofed), false);
                CountBuffer = Count.ToString();

                if (Scribe.mode == LoadSaveMode.PostLoadInit)
                {
                    // Older saves (or a removed stuff mod) can have a stuffable thing without valid stuff
                    Stuff = ScenPartUtils.GetValidStuffFor(Thing, Stuff);
                }
            }
        }
    }
}
