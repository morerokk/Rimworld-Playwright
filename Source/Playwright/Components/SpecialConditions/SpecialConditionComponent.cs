using Rokk.Playwright.Addons;
using Rokk.Playwright.Utilities;
using Rokk.Playwright.UI;
using System.Collections.Generic;

using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public abstract class SpecialConditionComponent : PlaywrightComponent
    {
        /// <summary>
        /// If true, a question mark button that shows help text will be shown on the component UI.
        /// Expects the translation key "Playwright.Components.{ComponentId}.Help" to be present.
        /// </summary>
        public virtual bool HasHelp => false;

        public virtual void DoSpecialConditionContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            Text.Font = GameFont.Medium;
            specialConditionContentListing.Label(NameTranslated);
            Text.Font = GameFont.Small;
            specialConditionContentListing.Gap();
            specialConditionContentListing.Label(DescriptionTranslated);
            DoSettingsContents(specialConditionContentListing);
        }

        public virtual void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {

        }

        public static List<SpecialConditionComponent> GetAvailableSpecialConditions()
        {
            var result = new List<SpecialConditionComponent>();

            var playwrightSpecialConditions = new List<SpecialConditionComponent>()
            {
                new DisableIncidentsSpecialCondition(),
                new PermanentGameConditionsSpecialCondition(),
                new ScheduledIncidentsSpecialCondition(),
                new PlanetkillerSpecialCondition(),
                new ForcedTraitsSpecialCondition(),
                new DeathExplosionSpecialCondition(),
                new PrepareHaphazardlySpecialCondition(),
                new StatMultiplierSpecialCondition(),
                new MorePsycastersSpecialCondition(),
                new XenotypeSwapSpecialCondition(),
                new DisableMechanoidSignalSpecialCondition(),
                new PursuingMechanoidsSpecialCondition(),
                new UnwaveringLoyaltySpecialCondition(),
                new DisableManInBlackSpecialCondition()
            };

            foreach (SpecialConditionComponent specialCondition in playwrightSpecialConditions)
            {
                if (specialCondition.IsAvailable)
                {
                    result.Add(specialCondition);
                }
            }

            // Registered components are single shared instances, hand out a copy so that settings don't leak between editor sessions
            foreach (SpecialConditionComponent specialCondition in ComponentRegistration.SpecialConditions)
            {
                if (specialCondition.IsAvailable)
                {
                    result.Add(ScribeUtils.DeepCopy(specialCondition) ?? specialCondition);
                }
            }

            return result;
        }
    }
}
