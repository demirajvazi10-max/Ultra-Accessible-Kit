using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace UltraAccessibleKit
{
    /// <summary>One problem found by <see cref="AccessibilityAudit"/>.</summary>
    public sealed class AuditIssue
    {
        internal AuditIssue(DependencyObject element, string description, string problem)
        {
            Element = element;
            Description = description;
            Problem = problem;
        }

        /// <summary>The control with the problem.</summary>
        public DependencyObject Element { get; }

        /// <summary>Which control it is: type, x:Name and visible text where available.</summary>
        public string Description { get; }

        /// <summary>What is wrong, in plain words.</summary>
        public string Problem { get; }

        /// <inheritdoc/>
        public override string ToString() => $"{Description}: {Problem}";
    }

    /// <summary>
    /// A quick developer check of a window for the most common accessibility
    /// mistakes: input fields a screen reader can't name, buttons without any
    /// text, buttons taken out of the Tab order, and text whose color is too
    /// close to its background to read (WCAG contrast below 4.5:1).
    /// </summary>
    /// <remarks>
    /// It only looks at what is currently visible, so run it with the window
    /// open (e.g. from a debug-only menu item, or set
    /// <see cref="Bootstrap.AuditInDebugger"/>). It changes nothing.
    /// </remarks>
    public static class AccessibilityAudit
    {
        /// <summary>The minimum contrast ratio for normal text (WCAG 2 level AA).</summary>
        public const double MinimumContrast = 4.5;

        /// <summary>Checks a window (or any part of one) and returns the problems found.</summary>
        public static IReadOnlyList<AuditIssue> Check(DependencyObject root)
        {
            var issues = new List<AuditIssue>();
            if (root != null) Walk(root, issues);
            return issues;
        }

        /// <summary>Checks a window and writes the result to the debugger's Output window.</summary>
        public static void WriteToDebugger(DependencyObject root)
        {
            var issues = Check(root);
            string title = root is Window w ? w.Title : root?.GetType().Name ?? "";
            Debug.WriteLine(issues.Count == 0
                ? $"[UltraAccessibleKit] {title}: no accessibility problems found."
                : $"[UltraAccessibleKit] {title}: {issues.Count} accessibility problem(s):");
            foreach (var issue in issues) Debug.WriteLine("  - " + issue);
        }

        private static void Walk(DependencyObject node, List<AuditIssue> issues)
        {
            if (node is UIElement ui && !ui.IsVisible) return;

            CheckElement(node, issues);

            // Don't descend into the inside of controls that are reported as one
            // thing (a ComboBox's own toggle button, a button's own text block).
            if (node is ComboBox || node is ButtonBase || node is TextBoxBase || node is PasswordBox) return;

            int count = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < count; i++)
                Walk(VisualTreeHelper.GetChild(node, i), issues);
        }

        private static void CheckElement(DependencyObject node, List<AuditIssue> issues)
        {
            bool hasName = !string.IsNullOrWhiteSpace(AutomationProperties.GetName(node)) ||
                           AutomationProperties.GetLabeledBy(node) != null;

            switch (node)
            {
                case TextBoxBase or PasswordBox or ComboBox or Slider or DatePicker when !hasName && IsInsideTemplate(node) == false:
                    issues.Add(new AuditIssue(node, Describe(node),
                        "has no screen-reader name. Set AutomationProperties.Name, or put a Label with Target pointing to it."));
                    break;

                case ButtonBase b when b.Focusable && !hasName && b.Content is not string && Bootstrap.TextOf(b.Content) == null && Bootstrap.TextOf(b.ToolTip) == null && !IsInsideTemplate(b):
                    issues.Add(new AuditIssue(node, Describe(node),
                        "has no text a screen reader can read (e.g. an icon only). Set AutomationProperties.Name or a ToolTip."));
                    break;
            }

            if (node is ButtonBase btn && btn.Focusable && !KeyboardNavigationIsTabStop(btn) && !IsInsideTemplate(btn))
                issues.Add(new AuditIssue(node, Describe(node), "can't be reached with Tab (IsTabStop is False)."));

            if (node is TextBlock tb && !string.IsNullOrWhiteSpace(tb.Text) && tb.IsEnabled)
            {
                var fg = (tb.Foreground as SolidColorBrush)?.Color;
                var bg = FindBackground(tb);
                if (fg.HasValue && bg.HasValue && fg.Value.A > 200)
                {
                    double ratio = ContrastRatio(fg.Value, bg.Value);
                    if (ratio < MinimumContrast)
                        issues.Add(new AuditIssue(node, Describe(node),
                            $"text contrast is {ratio:0.0}:1 against its background (needs at least {MinimumContrast}:1)."));
                }
            }
        }

        private static bool KeyboardNavigationIsTabStop(DependencyObject d) => (bool)d.GetValue(System.Windows.Input.KeyboardNavigation.IsTabStopProperty);

        private static bool IsInsideTemplate(DependencyObject d) => d is FrameworkElement fe && fe.TemplatedParent != null;

        private static Color? FindBackground(DependencyObject start)
        {
            for (var d = VisualTreeHelper.GetParent(start); d != null; d = VisualTreeHelper.GetParent(d))
            {
                Brush? brush = d switch
                {
                    Panel p => p.Background,
                    Border b => b.Background,
                    Control c => c.Background,
                    _ => null
                };
                if (brush is SolidColorBrush s && s.Color.A > 200) return s.Color;
                if (brush != null && brush is not SolidColorBrush) return null; // gradient / image: can't judge
            }
            return null;
        }

        /// <summary>WCAG 2 contrast ratio between two colors (1 to 21).</summary>
        public static double ContrastRatio(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        private static double Luminance(Color c)
        {
            static double Channel(byte v)
            {
                double s = v / 255.0;
                return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        private static string Describe(DependencyObject d)
        {
            string type = d.GetType().Name;
            string name = d is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name) ? $" \"{fe.Name}\"" : "";
            string? text = d switch
            {
                TextBlock tb => tb.Text,
                ContentControl cc => Bootstrap.TextOf(cc.Content),
                _ => null
            };
            if (!string.IsNullOrWhiteSpace(text))
            {
                text = text!.Length > 40 ? text.Substring(0, 40) + "…" : text;
                return $"{type}{name} ({text})";
            }
            return type + name;
        }
    }
}
