using RimWorld;
using Rokk.Playwright.Composer;
using System.Collections.Generic;
using Verse;

namespace Rokk.Playwright.Components
{
    /// <summary>
    /// The base class for any Playwright component.
    /// </summary>
    /// <remarks>
    /// When extending this, ensure the constructor is safe, as a new instance must be created for <see cref="IsAvailable"/> to be callable.
    /// </remarks>
    public abstract class PlaywrightComponent : IExposable
    {
        /// <summary>
        /// The ID for this component. Must be unique and should be prefixed with the type of component it is.
        /// Example: "Origins.CoolDude"
        /// If you are making an addon or a compatibility mod, try to use a unique prefix, as ID's must be unique.
        /// Example: "Origins.Compat_foobarmod_CoolDude"
        /// </summary>
        public abstract string Id { get; }

        /// <summary>
        /// Whether this component is currently available.
        /// Can be available/unavailable for any reason, such as depending on whether an expansion or another mod is loaded.
        /// If false, this component will not be shown in the Playwright designer, and can't be loaded from a saved Playwright.
        /// </summary>
        public virtual bool IsAvailable => true;

        /// <summary>
        /// Whether this component can do anything for the current Playwright, usually depending on its Origin
        /// (for example, a component that changes your starting Gravship is useless if you don't start with one).
        /// If false, this component isn't offered in the Playwright designer. If it was already chosen, it stays until the player removes it.
        /// </summary>
        /// <remarks>
        /// This is checked every frame, because some origins have settings that can change the outcome (like the arrival method of the Custom origin).
        /// </remarks>
        public virtual bool IsAvailableFor(PlaywrightStructure playwright)
        {
            return true;
        }

        /// <summary>
        /// Whether this component replaces the map that the player starts on (for example, with a city or a space ship).
        /// Only one thing can do that, so use <see cref="PlaywrightStructure.ReplacesStartingMap"/> in <see cref="IsAvailableFor(PlaywrightStructure)"/>
        /// to not offer your component if something else already does.
        /// </summary>
        public virtual bool ReplacesStartingMap => false;

        public virtual string Name => "Playwright.Components." + this.Id;
        public virtual string Description => "Playwright.Components." + this.Id + ".Description";
        public virtual string NameTranslated => Name.Translate();
        public virtual string DescriptionTranslated => Description.Translate();
        public virtual string DescriptionShort => "Playwright.Components." + this.Id + ".DescriptionShort";
        /// <summary>
        /// Short description that is generally used for tooltips.
        /// </summary>
        public virtual string DescriptionShortTranslated => DescriptionShort.Translate();

        /// <summary>
        /// Mutates the scenario and its parts based on what this component does (such as adding a ScenPart for forced goodwill or removing a pre-existing part).
        /// Called when a Playwright is compiled into a scenario.
        /// </summary>
        public virtual void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {

        }

        /// <summary>
        /// The order in which components get to claim parts when a scenario is imported. Higher goes first.
        /// Give components that claim several parts at once (or parts another component would also want) a higher priority,
        /// and catch-all components (like "disable incidents") a lower one.
        /// </summary>
        public virtual int ImportPriority => 0;

        /// <summary>
        /// Called on a fresh instance of this component when a scenario is imported.
        /// If the scenario contains parts that this component would generate, configure this component from them,
        /// claim the parts through <paramref name="context"/> and return true. The component is then added to the imported Playwright.
        /// Any part that no component claims ends up in the Custom Parts tab.
        /// </summary>
        /// <remarks>
        /// By default, claims the parts this component generates with its current (default) settings, if all of them are in the scenario.
        /// That's all a component without settings needs. Components with settings should override this,
        /// typically by setting themselves up from the parts and calling <see cref="ScenarioImportContext.TryClaim(PlaywrightComponent)"/>
        /// or <see cref="ScenarioImportContext.TryClaimEntries"/>, which only claim parts if the component generates them exactly.
        /// </remarks>
        public virtual bool TryImport(ScenarioImportContext context)
        {
            return context.TryClaim(this);
        }

        /// <summary>
        /// <see cref="IExposable"/>, needed to serialize the Playwright structure with Scribe.
        /// If your component doesn't have any extra settings, you don't have to override this.
        /// If your component has settings, ensure you call <see cref="Scribe_Values.Look{T}(ref T, string, T, bool)"/> etc. on them.
        /// </summary>
        public virtual void ExposeData()
        {

        }
    }
}
