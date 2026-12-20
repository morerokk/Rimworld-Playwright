using Rokk.Playwright.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.UI
{
    public static class PlaywrightDrawHelper
    {
        /// <summary>
        /// Draws a button that can't be clicked right now, greyed out as a whole (background and label).
        /// There's no hover highlight and no click, so pair it with a tooltip explaining why it's disabled.
        /// </summary>
        public static void DrawDisabledButton(Rect rect, string label)
        {
            Color oldColor = GUI.color;
            TextAnchor oldAnchor = Text.Anchor;

            // Widgets.InactiveColor is the game's own color for disabled controls
            GUI.color = Widgets.InactiveColor;
            Widgets.DrawAtlas(rect, Widgets.ButtonBGAtlas);
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect, label);

            Text.Anchor = oldAnchor;
            GUI.color = oldColor;
        }

        public static Rect RectWithMargin(Rect contentRect, float margin)
        {
            return new Rect(contentRect.x + margin, contentRect.y + margin, contentRect.width - (margin * 2), contentRect.height - (margin * 2));
        }

        public static Rect RectForLabel(Rect contentRect, string text)
        {
            float height = Text.CalcHeight(text, contentRect.width);
            return new Rect(contentRect.x, contentRect.y, contentRect.width, height);
        }

        public static Rect NextLabel(Rect contentRect, string label, float margin = 0f)
        {
            if (margin != 0f)
            {
                contentRect = RectWithMargin(contentRect, margin);
            }

            Rect rect = RectForLabel(contentRect, label);
            Widgets.Label(rect, label);
            return new Rect(contentRect.x, contentRect.y + rect.height, contentRect.width, contentRect.height - rect.height);
        }

        public static Rect NextLabelTranslated(Rect contentRect, string translationKey, float margin = 0f)
        {
            if (margin != 0f)
            {
                contentRect = RectWithMargin(contentRect, margin);
            }

            string translated = translationKey.Translate();
            Rect rect = RectForLabel(contentRect, translated);
            Widgets.Label(rect, translated);
            return new Rect(contentRect.x, contentRect.y + rect.height, contentRect.width, contentRect.height - rect.height);
        }

        public static Rect DrawInTopRight(Rect contentRect, Texture2D tex, float margin = 0f, float scale = 1f)
        {
            Rect drawRect = new Rect(0, 0, tex.width * scale, tex.height * scale);
            drawRect.x = (contentRect.x + contentRect.width) - drawRect.width - margin;
            drawRect.y = contentRect.y + margin;
            GUI.DrawTexture(drawRect, tex);
            return drawRect;
        }

        public static bool DrawButtonInTopRight(Rect contentRect, Texture2D tex, float margin = 0f, float scale = 1f)
        {
            Rect drawRect = new Rect(0, 0, tex.width * scale, tex.height * scale);
            drawRect.x = (contentRect.x + contentRect.width) - drawRect.width - margin;
            drawRect.y = contentRect.y + margin;
            return Widgets.ButtonImage(drawRect, tex);
        }

        public static void DrawBottomLine(Rect inRect, Color color, float width)
        {
            Widgets.DrawLine(new Vector2(inRect.x, inRect.y + inRect.height), new Vector2(inRect.x + inRect.width, inRect.y + inRect.height), color, width);
        }

        public static Rect GetCenteredLabelRect(Rect inRect, string text)
        {
            Vector2 textSize = Text.CalcSize(text);
            float horizontalMargin = (inRect.width - textSize.x) * 0.5f;
            float verticalMargin = (inRect.height - textSize.y) * 0.5f;
            return new Rect(inRect.x + horizontalMargin, inRect.y + verticalMargin, inRect.width - horizontalMargin * 2f, inRect.height - verticalMargin * 2f);
        }

        public static Rect GetVerticallyCenteredLabelRect(Rect inRect, string text)
        {
            float textHeight = Text.CalcHeight(text, inRect.width);
            float verticalMargin = (inRect.height - textHeight) * 0.5f;
            Rect result = new Rect(inRect);
            result.y += verticalMargin;
            result.height -= verticalMargin;
            return result;
        }

        public static void DrawTextureWithColorFitted(Rect inRect, Texture2D texture, Color color, float scale = 1f)
        {
            Color oldColor = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * oldColor.a);

            Widgets.DrawTextureFitted(inRect, texture, scale);

            GUI.color = oldColor;
        }

        /// <summary>
        /// Draws a list of simple removable def items for a Playwright component's settings.
        /// </summary>
        /// <remarks>
        /// For example, this can be used to draw a list of selected disabled game incidents, or a list of vehicles to start with.
        /// </remarks>
        public static void DrawComponentSimpleItems<T>(Listing_AutoFitVertical listing, IEnumerable<T> items, Func<T, string> labelGetter, Action<T> onDeleteClicked, bool indent = false)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            float oldWidth = listing.ColumnWidth;
            if (indent)
            {
                listing.ColumnWidth *= 0.9f;
            }

            foreach (var item in items.ToList())
            {
                Rect deleteButtonRect = listing.GetRect(0f);
                deleteButtonRect.height = 25f;

                Rect rowRect = listing.GetRect(25f);
                Widgets.Label(rowRect, labelGetter(item));
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    onDeleteClicked(item);
                    SoundUtils.PlayRemove();
                }
            }
            listing.ColumnWidth = oldWidth;
        }

        /// <summary>
        /// Draws a list of simple removable def items for a Playwright component's settings.
        /// </summary>
        /// <remarks>
        /// For example, this can be used to draw a list of selected disabled game incidents, or a list of vehicles to start with.
        /// </remarks>
        public static void DrawComponentSimpleItems<T>(Listing_AutoFitVertical listing, IEnumerable<T> items, Func<T, string> labelGetter, Func<T, Texture2D> iconTexGetter, Func<T, Color> iconColorGetter, Action<T> onDeleteClicked, bool indent = false)
        {
            Texture2D deleteTex = TextureUtils.DeleteButtonTex;

            float oldWidth = listing.ColumnWidth;
            if (indent)
            {
                listing.ColumnWidth *= 0.9f;
            }

            foreach (var item in items.ToList())
            {
                Rect deleteButtonRect = listing.GetRect(0f);
                deleteButtonRect.height = 25f;

                Rect rowRect = listing.GetRect(25f);

                // Icon
                Rect iconRect = new Rect(rowRect);
                iconRect.width *= 0.1f;
                Texture2D icon = iconTexGetter(item);
                if (icon != null)
                {
                    PlaywrightDrawHelper.DrawTextureWithColorFitted(iconRect, icon, iconColorGetter(item), 1f);
                }

                // Label
                Rect labelRect = new Rect(rowRect);
                labelRect.width *= 0.9f;
                labelRect.x += iconRect.width;
                Widgets.Label(labelRect, labelGetter(item));

                // Delete
                if (PlaywrightDrawHelper.DrawButtonInTopRight(deleteButtonRect, deleteTex, 0f, 0.4f))
                {
                    onDeleteClicked(item);
                    SoundUtils.PlayRemove();
                }
            }
            listing.ColumnWidth = oldWidth;
        }
    }
}
