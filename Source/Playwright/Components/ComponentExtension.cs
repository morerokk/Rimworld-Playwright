using RimWorld;
using Rokk.Playwright.Addons;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Components
{
    /// <summary>
    /// Adds extra settings and/or scenario parts to an existing component.
    /// For example, a compatibility layer can use this to add another mod's options to one of Playwright's boons.
    /// </summary>
    /// <remarks>
    /// Usually, you should inherit from <see cref="ComponentExtension{TComponent}"/> instead.
    /// Register it with <see cref="ComponentRegistration.RegisterExtension{TExtension}"/>.
    /// Every component instance gets its own instance of the extension, which is saved together with the component.
    /// A component can only have one of each type of extension.
    /// </remarks>
    public abstract class ComponentExtension : IExposable
    {
        /// <summary>
        /// The component that this extension belongs to. Not available in the constructor or in <see cref="ExposeData"/>.
        /// </summary>
        public PlaywrightComponent Owner { get; internal set; }

        /// <summary>
        /// Whether this extension should be added to the given component.
        /// </summary>
        public abstract bool CanExtend(PlaywrightComponent component);

        /// <summary>
        /// Draw extra settings, below the component's own settings.
        /// </summary>
        public virtual void DoSettingsContents(Listing_AutoFitVertical listing)
        {

        }

        /// <summary>
        /// Mutates the scenario and its parts. Called right after the component's own <see cref="PlaywrightComponent.MutateScenario(Scenario, List{ScenPart})"/>.
        /// </summary>
        /// <remarks>
        /// With its default settings, an extension shouldn't change anything.
        /// </remarks>
        public virtual void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {

        }

        /// <summary>
        /// Called when a scenario is imported, after the component was configured from it and claimed its own parts.
        /// Set up the extension from the parts it recognizes, and claim those with <see cref="ScenarioImportContext.Consume(ScenPart)"/>.
        /// Not called for components that weren't in the scenario.
        /// </summary>
        public virtual void Import(ScenarioImportContext context)
        {

        }

        /// <summary>
        /// Save or load the extension's settings.
        /// </summary>
        public virtual void ExposeData()
        {

        }
    }

    /// <summary>
    /// A <see cref="ComponentExtension"/> for a specific type of component, including anything that inherits from it.
    /// </summary>
    public abstract class ComponentExtension<TComponent> : ComponentExtension where TComponent : PlaywrightComponent
    {
        /// <summary>
        /// The component that this extension belongs to. Not available in the constructor or in <see cref="ComponentExtension.ExposeData"/>.
        /// </summary>
        protected TComponent Component => (TComponent)Owner;

        public override bool CanExtend(PlaywrightComponent component)
        {
            return component is TComponent;
        }
    }
}
