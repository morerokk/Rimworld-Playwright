using HarmonyLib;
using RimWorld;
using Rokk.Playwright.PatchCheckers;
using Rokk.Playwright.ScenParts;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Patches
{
    // When an item is sold to a trader, if there are any "Win condition: sell items" parts, notify those scenparts of the trade occurring.
    // Pawns (prisoners, slaves, animals) have their own override of ResolveTrade, see Tradeable_Pawn_ResolveTradePatches below.
    [HarmonyPatchCategory(WinConditionPatchChecker.TradeCategory)]
    [HarmonyPatch(typeof(Tradeable), nameof(Tradeable.ResolveTrade))]
    public static class Tradeable_ResolveTradePatches
    {
        public struct SoldThing
        {
            public ThingDef Def;
            public int Count;
        }

        // Because ResolveTrade removes the sold Things from Tradeable.thingsColony,
        // we have to store it in a prefix and then read it out again in the postfix when the trade actually happened.
        [HarmonyPrefix]
        internal static void Prefix(Tradeable __instance, out SoldThing __state)
        {
            __state = default;

            if (__instance.ActionToDo != TradeAction.PlayerSells)
            {
                return;
            }

            // Currency (silver) moving to the trader is the player paying for something they bought, not something being sold
            if (__instance.IsCurrency || __instance.IsFavor)
            {
                return;
            }

            // Don't use HasAnyThing here: it calls AnyThing, which is the thing that logs.
            if (__instance.FirstThingColony == null && __instance.FirstThingTrader == null)
            {
                return;
            }

            __state = new SoldThing
            {
                Def = __instance.ThingDef,
                Count = __instance.CountToTransferToDestination
            };
        }

        [HarmonyPostfix]
        internal static void Postfix(SoldThing __state)
        {
            if (__state.Def == null || __state.Count <= 0)
            {
                return;
            }

            Scenario scenario = Find.Scenario;
            if (scenario == null)
            {
                return;
            }

            foreach (WinCondition_SellItems part in scenario.AllParts.OfType<WinCondition_SellItems>())
            {
                part.NotifyThingSoldToTrader(__state.Def, __state.Count);
            }

            if (TradeSession.trader?.Faction == null)
            {
                return;
            }

            foreach (WinCondition_SellItemsToFaction part in scenario.AllParts.OfType<WinCondition_SellItemsToFaction>())
            {
                part.NotifyThingSoldToTrader(__state.Def, __state.Count, TradeSession.trader.Faction);
            }
        }
    }

    // Tradeable_Pawn overrides ResolveTrade without calling base, so it needs its own patch to count sold prisoners, slaves and animals.
    // The pawn's race def (e.g. Human) is what counts as the "item" sold.
    [HarmonyPatchCategory(WinConditionPatchChecker.TradeCategory)]
    [HarmonyPatch(typeof(Tradeable_Pawn), nameof(Tradeable_Pawn.ResolveTrade))]
    public static class Tradeable_Pawn_ResolveTradePatches
    {
        [HarmonyPrefix]
        static void Prefix(Tradeable_Pawn __instance, out Tradeable_ResolveTradePatches.SoldThing __state)
        {
            Tradeable_ResolveTradePatches.Prefix(__instance, out __state);
        }

        [HarmonyPostfix]
        static void Postfix(Tradeable_ResolveTradePatches.SoldThing __state)
        {
            Tradeable_ResolveTradePatches.Postfix(__state);
        }
    }
}
