using Rokk.Playwright.Components;
using Rokk.Playwright.Composer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace Rokk.Playwright.UI
{
    /// <summary>
    /// Shows what an imported scenario was turned into, and anything that couldn't be imported exactly.
    /// </summary>
    public class ScenarioImportReportWindow : Window
    {
        private readonly string ReportText;
        // The roundtrip check's first line is drawn in pieces, so that the answer can have its own color
        private readonly string RoundtripPrefix;
        private readonly string RoundtripAnswer;
        private readonly string RoundtripSuffix;
        private readonly Color RoundtripAnswerColor;
        private readonly string RoundtripText;
        private Vector2 ScrollPos = Vector2.zero;

        private const float SectionGap = 24f;
        private static readonly Color RoundtripYesColor = new Color(0.4f, 0.85f, 0.4f);
        private static readonly Color RoundtripNoColor = new Color(1f, 0.85f, 0.3f);

        public override Vector2 InitialSize => new Vector2(650, 700);

        public ScenarioImportReportWindow(ScenarioImportResult result) : base()
        {
            this.doCloseButton = true;
            this.closeOnClickedOutside = true;
            this.absorbInputAroundWindow = true;
            ReportText = MakeReportText(result);
            bool identical = IsIdentical(result);
            RoundtripAnswer = identical ? "Playwright.Import.Report.Roundtrip.Yes".Translate().ToString() : "Playwright.Import.Report.Roundtrip.No".Translate().ToString();
            RoundtripAnswerColor = identical ? RoundtripYesColor : RoundtripNoColor;
            // Rich text color tags don't render in labels, so split the translated line around the answer instead
            const string Placeholder = "PLAYWRIGHTANSWER";
            string header = "Playwright.Import.Report.Roundtrip".Translate(Placeholder).ToString();
            int placeholderIndex = header.IndexOf(Placeholder, StringComparison.Ordinal);
            if (placeholderIndex >= 0)
            {
                RoundtripPrefix = header.Substring(0, placeholderIndex);
                RoundtripSuffix = header.Substring(placeholderIndex + Placeholder.Length);
            }
            else
            {
                RoundtripPrefix = header + " ";
                RoundtripSuffix = "";
            }
            RoundtripText = MakeRoundtripText(result);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, 35f);
            Text.Font = GameFont.Medium;
            Widgets.Label(titleRect, "Playwright.Import.Report.Title".Translate());
            Text.Font = GameFont.Small;

            Rect outRect = new Rect(inRect.x, titleRect.yMax + 5f, inRect.width, inRect.height - titleRect.height - 5f - CloseButSize.y - 10f);
            float width = outRect.width - 16f;
            float reportHeight = Text.CalcHeight(ReportText, width);
            float headerHeight = Text.LineHeight;
            float roundtripHeight = headerHeight + Text.CalcHeight(RoundtripText, width);
            Rect viewRect = new Rect(0f, 0f, width, reportHeight + SectionGap + roundtripHeight);
            Widgets.BeginScrollView(outRect, ref ScrollPos, viewRect);

            Widgets.Label(new Rect(0f, 0f, width, reportHeight), ReportText);

            // The roundtrip check gets its own section, so it can be seen at a glance
            float separatorY = reportHeight + SectionGap / 2f;
            GUI.color = Widgets.SeparatorLineColor;
            Widgets.DrawLineHorizontal(0f, separatorY, width);
            GUI.color = Color.white;
            float y = reportHeight + SectionGap;
            float x = 0f;
            DrawInline(ref x, y, headerHeight, RoundtripPrefix, Color.white);
            DrawInline(ref x, y, headerHeight, RoundtripAnswer, RoundtripAnswerColor);
            DrawInline(ref x, y, headerHeight, RoundtripSuffix, Color.white);
            Widgets.Label(new Rect(0f, y + headerHeight, width, roundtripHeight - headerHeight), RoundtripText);

            Widgets.EndScrollView();
        }

        private static string MakeReportText(ScenarioImportResult result)
        {
            var sb = new StringBuilder();
            string nl = Environment.NewLine;
            var structure = result.Structure;

            sb.Append("Playwright.Import.Report.Intro".Translate(result.SourceName ?? "-"));
            sb.Append(nl + nl);

            sb.Append("Playwright.Import.Report.Origin".Translate(structure.Origin?.NameTranslated ?? "-"));
            sb.Append(nl);

            AppendComponents(sb, "Playwright.Import.Report.Boons", structure.Boons);
            AppendComponents(sb, "Playwright.Import.Report.WinConditions", structure.WinConditions);
            AppendComponents(sb, "Playwright.Import.Report.SpecialConditions", structure.SpecialConditions);

            sb.Append(nl);
            if (result.CustomPartCount > 0)
            {
                sb.Append("Playwright.Import.Report.CustomParts".Translate(result.CustomPartCount));
                foreach (var label in structure.CustomScenParts.Select(part => SafeLabel(part)))
                {
                    sb.Append(nl + "- " + label);
                }
            }
            else
            {
                sb.Append("Playwright.Import.Report.NoCustomParts".Translate());
            }

            foreach (string note in result.Notes)
            {
                sb.Append(nl + nl + note);
            }

            return sb.ToString();
        }

        private static void DrawInline(ref float x, float y, float height, string text, Color color)
        {
            if (text.NullOrEmpty())
            {
                return;
            }
            float width = Text.CalcSize(text).x;
            GUI.color = color;
            Widgets.Label(new Rect(x, y, width + 1f, height), text);
            GUI.color = Color.white;
            x += width;
        }

        private static bool IsIdentical(ScenarioImportResult result)
        {
            return result.BuildError == null && result.MissingParts.Count == 0 && result.AddedParts.Count == 0;
        }

        /// <summary>
        /// The explanation under the roundtrip check: whether the playwright generates the exact same scenario as the original, and if not, why not.
        /// </summary>
        private static string MakeRoundtripText(ScenarioImportResult result)
        {
            var sb = new StringBuilder();
            string nl = Environment.NewLine;
            bool identical = IsIdentical(result);

            if (result.BuildError != null)
            {
                sb.Append("Playwright.Import.Report.BuildError".Translate(result.BuildError));
            }
            else if (identical)
            {
                sb.Append("Playwright.Import.Report.Identical".Translate());
            }
            else
            {
                sb.Append("Playwright.Import.Report.Different".Translate());
                if (result.MissingParts.Count > 0)
                {
                    sb.Append(nl + nl);
                    sb.Append("Playwright.Import.Report.Missing".Translate());
                    AppendGroupedLabels(sb, result.MissingParts);
                }
                if (result.AddedParts.Count > 0)
                {
                    sb.Append(nl + nl);
                    sb.Append("Playwright.Import.Report.Added".Translate());
                    AppendGroupedLabels(sb, result.AddedParts);
                }
            }

            return sb.ToString();
        }

        private static void AppendComponents<T>(StringBuilder sb, string key, List<T> components) where T : PlaywrightComponent
        {
            if (components.Count == 0)
            {
                return;
            }
            sb.Append(Environment.NewLine);
            sb.Append(key.Translate(string.Join(", ", components.Select(c => c.NameTranslated))));
        }

        private static void AppendGroupedLabels(StringBuilder sb, List<string> labels)
        {
            foreach (var group in labels.GroupBy(label => label))
            {
                int count = group.Count();
                sb.Append(Environment.NewLine + "- " + group.Key + (count > 1 ? " (x" + count + ")" : ""));
            }
        }

        private static string SafeLabel(RimWorld.ScenPart part)
        {
            try
            {
                return part.Label;
            }
            catch
            {
                return part.def?.defName ?? part.GetType().Name;
            }
        }
    }
}
