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
    /// Makes an absurdly big Rect when Begin() is called.
    /// When End() is called, saves the currently used height to reuse next time instead, letting the rect fit to its contents.
    /// Use Invalidate() to let the listing recalculate its size next time it begins.
    /// </summary>
    /// <remarks>
    /// You can use this the same way as a Listing_Standard.
    /// Call <see cref="GetScrollViewInnerRect(Rect)"/> to get an inner rect to use for your scrollview.
    /// </remarks>
    public class Listing_AutoFitVertical : Listing_Standard
    {
        public const float DefaultHeight = 99999f;
        public const float MarginBottom = 10f;

        public virtual Rect? FittedRect { get; protected set; }
        public virtual bool AutoInvalidateOnHeightExceeded { get; set; } = true;

        protected virtual Action InvalidateGroupHook { get; set; }

        public Listing_AutoFitVertical() : base()
        {

        }

        public Listing_AutoFitVertical(Action invalidateGroupHook) : base()
        {
            InvalidateGroupHook = invalidateGroupHook;
        }

        public override void Begin(Rect rect)
        {
            if (FittedRect == null)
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
            // If something inside the listing has invalidated the height (like a button), leave it for next frame
            if (FittedRect == null)
            {
                return;
            }
            Rect rect = FittedRect.Value;
            rect.height = curY + MarginBottom;
            FittedRect = rect;
            // We assume that an AutoFitVertical implies you just want a scrollable vertical list with a known width.
            // If curX is greater than the column width, oops, we've made a new column! Things are almost certain to silently break and not render.
            // In this case, we force an Invalidate.
            // This is NOT a replacement for managing Invalidate calls yourself, as it would still look weird if the listing was never able to shrink.
            // This is just a last chance to ensure my stupid chud son that I hate doesn't silently stop rendering content with no indication that something is wrong.
            // (Checking curX is the only way without Harmony, as all methods that make new columns are non-virtual)
            if (AutoInvalidateOnHeightExceeded && curX > ColumnWidth)
            {
                Invalidate();
            }
        }

        /// <summary>
        /// Resets the calculated height to default.
        /// Useful if the contents of the listing have changed.
        /// </summary>
        public virtual void Invalidate()
        {
            FittedRect = null;
        }

        /// <summary>
        /// If this instance was constructed with a hook, calls the hook.
        /// If not constructed with a hook, just calls <see cref="Invalidate"/>.
        /// Useful for when multiple auto-listings have to be invalidated when something happens.
        /// (For instance, ExtraItemsBoon may add content to the scenario's summary elsewhere, which requires the summary to expand)
        /// </summary>
        public virtual void InvalidateGroup()
        {
            if (InvalidateGroupHook != null)
            {
                InvalidateGroupHook();
            }
            else
            {
                Invalidate();
            }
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
