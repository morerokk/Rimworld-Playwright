using System;
using System.Xml;
using Verse;

namespace Rokk.Playwright.Utilities
{
    public static class ScribeUtils
    {
        /// <summary>
        /// Makes an independent copy of a saveable object, by saving it to XML and loading it back.
        /// The copy is exactly what you'd get by saving the object to a file and loading it again,
        /// so anything not saved in ExposeData will be at its default value.
        /// Only works outside of any other saving/loading. Returns null if copying fails.
        /// </summary>
        public static T DeepCopy<T>(T original) where T : class, IExposable
        {
            if (original == null)
            {
                return null;
            }

            if (Scribe.mode != LoadSaveMode.Inactive)
            {
                Log.Error($"[Playwright] Tried to copy a {original.GetType().Name} while already saving or loading ({Scribe.mode}).");
                return null;
            }

            string xml = Scribe.saver.DebugOutputFor(original);
            if (xml.NullOrEmpty())
            {
                return null;
            }

            try
            {
                // DebugOutputFor writes the object as a root <saveable> node, wrap it so we can look it up by name
                XmlDocument document = new XmlDocument();
                document.LoadXml("<root>" + xml + "</root>");

                Scribe.loader.curXmlParent = document.DocumentElement;
                Scribe.mode = LoadSaveMode.LoadingVars;
                T copy = null;
                Scribe_Deep.Look(ref copy, "saveable");
                Scribe.loader.FinalizeLoading();
                return copy;
            }
            catch (Exception ex)
            {
                Log.Error($"[Playwright] Failed to copy a {original.GetType().Name}: {ex}");
                Scribe.ForceStop();
                return null;
            }
        }
    }
}
