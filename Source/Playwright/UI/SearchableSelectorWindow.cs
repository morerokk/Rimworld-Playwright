using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.UI
{
    /// <summary>
    /// FloatMenu alternative that lets you search. Is useful for very large float menus.
    /// </summary>
    public class SearchableSelectorWindow : Window
    {
        public override Vector2 InitialSize => new Vector2(600, 750);

        private List<FloatMenuOption> Options;

        private Vector2 ScrollPos;
        private Listing_AutoFitVertical SelectionListing = new Listing_AutoFitVertical();

        private Listing_Standard SearchListing = new Listing_Standard();
        private string SearchText = "";

        public SearchableSelectorWindow(List<FloatMenuOption> options) : base()
        {
            Options = options;
            this.closeOnClickedOutside = true;
            this.doCloseX = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            FieldInfo iconTexInfo = AccessTools.Field(typeof(FloatMenuOption), "iconTex");

            Rect searchRect = new Rect(inRect);
            searchRect.height *= 0.1f;

            Rect selectionRect = new Rect(inRect);
            selectionRect.height *= 0.9f;
            selectionRect.y += searchRect.height;

            // Draw search box
            SearchListing.Begin(searchRect);

            SearchListing.Label("Playwright.Search".Translate());
            SearchText = SearchListing.TextEntry(SearchText);

            SearchListing.End();

            // Draw option selector
            Rect innerRect = new Rect(selectionRect);
            innerRect.width -= Margin;
            innerRect = SelectionListing.GetScrollViewInnerRect(innerRect);

            Widgets.BeginScrollView(selectionRect, ref ScrollPos, innerRect);
            SelectionListing.Begin(innerRect);

            IEnumerable<FloatMenuOption> options = this.Options;
            if (!string.IsNullOrEmpty(SearchText))
            {
                options = options.Where(o => o.Label.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            }

            foreach (var option in options)
            {
                Rect rowRect = SelectionListing.GetRect(30f);
                Rect iconRect = new Rect(rowRect);
                iconRect.width *= 0.1f;
                Rect textRect = new Rect(rowRect);
                textRect.width *= 0.9f;
                textRect.x += iconRect.width;

                // We just need the mouseover background here, it doesn't need to indicate selection
                Widgets.DrawOptionBackground(rowRect, false);

                // Draw icon if it exists
                Texture2D iconTex = (Texture2D)iconTexInfo.GetValue(option);
                if (iconTex != null)
                {
                    var oldColor = GUI.color;
                    GUI.color = new Color(option.iconColor.r, option.iconColor.g, option.iconColor.b, option.iconColor.a * GUI.color.a);
                    Widgets.DrawTextureFitted(iconRect, iconTex, 1f);
                    GUI.color = oldColor;
                }
                // Draw label
                Rect centeredLabelRect = PlaywrightDrawHelper.GetVerticallyCenteredLabelRect(textRect, option.Label);
                Widgets.Label(centeredLabelRect, option.Label);

                // Execute action if clicked
                if (Widgets.ButtonInvisible(rowRect))
                {
                    option.action();
                    this.Close();
                }
            }

            SelectionListing.End();
            Widgets.EndScrollView();
        }

        public override void Notify_ClickOutsideWindow()
        {
            this.Close(true);
        }
    }
}
