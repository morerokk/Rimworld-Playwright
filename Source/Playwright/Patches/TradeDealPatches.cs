using HarmonyLib;
using RimWorld;
using Rokk.Playwright.PatchCheckers;
using Rokk.Playwright.ScenParts;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rokk.Playwright.Patches
{
    // When an item is sold to a trader, if there are any "Win condition: sell items to faction" parts, notify those scenparts of the trade occurring.
    [HarmonyPatchCategory(WinConditionPatchChecker.TradeFactionCategory)]
    [HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
    public static class TradeDeal_TryExecutePatches
    {
        [HarmonyPostfix]
        static void Postfix(bool __result, ref bool actuallyTraded, TradeDeal __instance)
        {
            if (!__result || !actuallyTraded)
            {
                return;
            }

            Scenario scenario = Find.Scenario;
            if (scenario == null)
            {
                return;
            }

            if (TradeSession.trader?.Faction == null)
            {
                return;
            }

            List<WinCondition_SellItemsToFaction> sellItemsToFactionParts = scenario.AllParts
                .Where(part => part.def == DefOfs.ScenPartDefOf.Playwright_WinCondition_SellItemsToFaction)
                .Cast<WinCondition_SellItemsToFaction>()
                .ToList();

            if (sellItemsToFactionParts.Count == 0)
            {
                return;
            }

            foreach (var tradeable in __instance.AllTradeables)
            {
                if (tradeable.ActionToDo != TradeAction.PlayerSells)
                {
                    continue;
                }

                foreach (var part in sellItemsToFactionParts)
                {
                    foreach (var thing in tradeable.thingsColony)
                    {
                        part.NotifyThingSoldToTrader(thing, TradeSession.trader.Faction);
                    }
                }
            }
        }
    }
}
