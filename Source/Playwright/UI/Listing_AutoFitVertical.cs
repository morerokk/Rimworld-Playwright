// This particular file (Listing_AutoFitVertical.cs) and all of its contents are released to the public domain, to the extent permitted by the RimWorld EULA.
// 
// If a jurisdiction does not recognize the public domain,
// this file (Listing_AutoFitVertical.cs) and all of its contents will be considered as licensed under the Creative Commons CC0 License instead, to the extent permitted by the RimWorld EULA.

using System;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.UI
{
    /// <summary>
    /// Helper class used for scrollable listings. Intended for use with scrollviews.
    /// </summary>
    /// <remarks>
    /// You can use this the same way as a Listing_Standard.
    /// Call <see cref="GetScrollViewInnerRect(Rect)"/> to get an inner rect to use for your scrollview.
    /// </remarks>
    /// Makes an absurdly big Rect when Begin() is called.
    /// When End() is called, saves the currently used height to reuse next time instead, letting the rect fit to its contents.
    /// Height is re-measured every Layout event.
    public class Listing_AutoFitVertical : Listing_Standard
    {
        public const float DefaultHeight = 99999f;
        public const float MarginBottom = 10f;

        public virtual Rect? FittedRect { get; protected set; }

        [Obsolete("Invalidation logic is no longer used, this listing now re-measures automatically. Will be removed in RimWorld 1.7.")]
        public virtual bool AutoInvalidateOnHeightExceeded { get; set; } = true;

        [Obsolete("Invalidation logic is no longer used, this listing now re-measures automatically. Will be removed in RimWorld 1.7.")]
        protected virtual Action InvalidateGroupHook { get; set; }

        public Listing_AutoFitVertical() : base()
        {

        }

        [Obsolete("Invalidation logic is no longer used, this listing now re-measures automatically. Will be removed in RimWorld 1.7.")]
        public Listing_AutoFitVertical(Action invalidateGroupHook) : base()
        {
            InvalidateGroupHook = invalidateGroupHook;
        }

        public override void Begin(Rect rect)
        {
            if (FittedRect == null || Event.current.type == EventType.Layout)
            {
                FittedRect = new Rect(rect)
                {
                    height = DefaultHeight
                };
            }
            base.Begin(FittedRect.Value);
        }

        public override void End()
        {
            base.End();
            if (FittedRect == null)
            {
                Log.WarningOnce("[Playwright] Listing_AutoFitVertical.FittedRect was null when calling End(), the UI may look weird. This should never happen.", 595900);
                return;
            }
            Rect rect = FittedRect.Value;
            rect.height = curY + MarginBottom;
            FittedRect = rect;
        }

        /// <summary>
        /// Resets the calculated height to default.
        /// Useful if the contents of the listing have changed.
        /// </summary>
        [Obsolete("Invalidation logic is no longer used, this listing now re-measures automatically. Will be removed in RimWorld 1.7.")]
        public virtual void Invalidate()
        {

        }

        /// <summary>
        /// If this instance was constructed with a hook, calls the hook.
        /// If not constructed with a hook, just calls <see cref="Invalidate"/>.
        /// Useful for when multiple auto-listings have to be invalidated when something happens.
        /// (For instance, ExtraItemsBoon may add content to the scenario's summary elsewhere, which requires the summary to expand)
        /// </summary>
        [Obsolete("Invalidation logic is no longer used, this listing now re-measures automatically. Will be removed in RimWorld 1.7.")]
        public virtual void InvalidateGroup()
        {

        }

        /// <summary>
        /// Get an inner rect for use with a scrollview.
        /// </summary>
        /// <param name="rect">The initial scrollview inner rect to use.</param>
        /// <returns>The rect parameter but with a very large height if this is the first draw, otherwise returns the rect fitted to its contents.</returns>
        public virtual Rect GetScrollViewInnerRect(Rect rect)
        {
            if (FittedRect == null)
            {
                return new Rect(rect)
                {
                    height = DefaultHeight
                };
            }
            return new Rect(FittedRect.Value);
        }
    }
}
