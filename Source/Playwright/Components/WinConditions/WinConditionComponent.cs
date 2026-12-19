using Rokk.Playwright.Addons;
using Rokk.Playwright.Utilities;
using Rokk.Playwright.UI;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Components.WinConditions
{
    /// <summary>
    /// Something the player can do to see the credits screen and be rewarded with a big fat "You won!" screen.
    /// This can be a goal like making the ship and getting off the planet.
    /// This could also be a much simpler or more abstract goal, like getting X colonists.
    /// </summary>
    public abstract class WinConditionComponent : PlaywrightComponent
    {
        /// <summary>
        /// If true, a question mark button that shows help text will be shown on the component UI.
        /// Expects the translation key "Playwright.Components.{ComponentId}.Help" to be present.
        /// </summary>
        public virtual bool HasHelp => false;

        public virtual void DoWinConditionContents(Listing_AutoFitVertical winConditionContentListing)
        {
            Text.Font = GameFont.Medium;
            winConditionContentListing.Label(NameTranslated);
            Text.Font = GameFont.Small;
            winConditionContentListing.Gap();
            winConditionContentListing.Label(DescriptionTranslated);
            DoSettingsContents(winConditionContentListing);
        }

        public virtual void DoSettingsContents(Listing_AutoFitVertical winConditionContentListing)
        {

        }

        public static List<WinConditionComponent> GetAvailableWinConditions()
        {
            var result = new List<WinConditionComponent>();

            var playwrightWinConditions = new List<WinConditionComponent>()
            {
                new ShipWinCondition(),
                new RoyalAscentWinCondition(),
                new ArchonexusWinCondition(),
                new ConquestWinCondition(),
                new ColonyWinCondition(),
                new RoyalCouncilWinCondition(),
                new TimeWinCondition(),
                new SellItemsWinCondition()
            };

            foreach (WinConditionComponent winCondition in playwrightWinConditions)
            {
                if (winCondition.IsAvailable)
                {
                    result.Add(winCondition);
                }
            }

            // Registered components are single shared instances, hand out a copy so that settings don't leak between editor sessions
            foreach (WinConditionComponent winCondition in ComponentRegistration.WinConditions)
            {
                if (winCondition.IsAvailable)
                {
                    result.Add(ScribeUtils.DeepCopy(winCondition) ?? winCondition);
                }
            }

            return result;
        }
    }
}
