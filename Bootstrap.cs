using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace UltraAccessibleKit
{
    /// <summary>
    /// One-call setup for the "silent" part of the kit: things that make an app
    /// more accessible without adding anything visible or touching existing XAML.
    /// </summary>
    /// <remarks>
    /// <para>Call <see cref="Initialize"/> once, early in App.xaml.cs. From then on
    /// every window is checked when it first gets keyboard focus, and every
    /// control is checked again when it gets focus itself, so controls added
    /// later (dialogs, pages, dynamic lists) are covered too.</para>
    /// <para>What it fills in is deliberately narrow and safe: only a
    /// <em>missing</em> screen-reader name, taken from the control's own visible
    /// text (a button's text, a header, a tooltip on an icon button), and the
    /// link between a <see cref="Label"/> and the control it names. It never
    /// overwrites a name the developer set, and it does not guess what an
    /// unlabeled text field is for.</para>
    /// </remarks>
    public static class Bootstrap
    {
        private static bool _initialized;
        private static readonly ConditionalWeakTable<Window, object> Scanned = new();

        /// <summary>
        /// When true, every window is also checked by <see cref="AccessibilityAudit"/>
        /// the first time it gets focus, and any problem is written to the
        /// debugger's Output window. Handy while developing; off by default.
        /// </summary>
        public static bool AuditInDebugger { get; set; }

        /// <summary>Starts the automatic labeling. Safe to call more than once.</summary>
        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            // Keyboard focus reaches every window that a user (or a screen reader)
            // works in, and the event tunnels through the window, so a class
            // handler on Window is reliably called. (A class handler for Loaded is
            // not: WPF only raises Loaded on elements that have handlers of their own.)
            EventManager.RegisterClassHandler(typeof(Window), Keyboard.PreviewGotKeyboardFocusEvent,
                new KeyboardFocusChangedEventHandler(OnPreviewGotKeyboardFocus), handledEventsToo: true);

            // Windows that are already open when Initialize() is called.
            var app = Application.Current;
            if (app != null)
                foreach (Window w in app.Windows) ScanWindow(w);
        }

        /// <summary>Fills in missing names in one window right now (and in everything inside it).</summary>
        public static void ScanWindow(Window window)
        {
            if (window == null) return;
            LabelTree(window);
            if (AuditInDebugger) AccessibilityAudit.WriteToDebugger(window);
        }

        /// <summary>Fills in missing names in an element and everything inside it, e.g. a page or panel added later.</summary>
        public static void LabelTree(DependencyObject root)
        {
            if (root == null) return;
            TryFill(root);
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
                LabelTree(VisualTreeHelper.GetChild(root, i));
        }

        private static void OnPreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is Window window && !Scanned.TryGetValue(window, out _))
            {
                Scanned.Add(window, new object());
                ScanWindow(window);
            }
            if (e.NewFocus is DependencyObject focused)
                TryFill(focused);
        }

        private static void TryFill(DependencyObject element)
        {
            if (element is Label label) { LinkLabel(label); return; }
            if (element is not UIElement) return;

            // Never overwrite a name, or a label link, the developer already set.
            if (!string.IsNullOrWhiteSpace(AutomationProperties.GetName(element))) return;
            if (AutomationProperties.GetLabeledBy(element) != null) return;

            // Plain text content or headers are left alone: WPF already gives them
            // to the screen reader, and it keeps following when the app changes the
            // text (Play -> Pause). A fixed name set here would go stale.
            string? text = element switch
            {
                ButtonBase b when b.Content is not string => TextOf(b.Content) ?? TextOf(b.ToolTip),
                HeaderedContentControl h when h.Header is not string && h.Header != null => TextOf(h.Header),
                HeaderedItemsControl h when h.Header is not string && h.Header != null => TextOf(h.Header),
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(text))
                AutomationProperties.SetName(element, text!);
        }

        // A Label with Target="{Binding ElementName=...}" names its target for
        // screen readers too, which WPF does not do on its own for every control.
        private static void LinkLabel(Label label)
        {
            if (label.Target is not UIElement target) return;
            if (!string.IsNullOrWhiteSpace(AutomationProperties.GetName(target))) return;
            if (AutomationProperties.GetLabeledBy(target) != null) return;
            AutomationProperties.SetLabeledBy(target, label);
        }

        /// <summary>
        /// The readable text of a control's content: a string, or the text of
        /// TextBlocks / AccessText inside it (e.g. an icon plus a caption).
        /// Access-key underscores are removed ("_Save" becomes "Save").
        /// </summary>
        internal static string? TextOf(object? content)
        {
            string? raw = content switch
            {
                null => null,
                string s => s,
                AccessText at => at.Text,
                TextBlock tb => TextOfTextBlock(tb),
                ToolTip tt => TextOf(tt.Content),
                DependencyObject d => CollectText(d),
                _ => null
            };
            return Clean(raw);
        }

        private static string TextOfTextBlock(TextBlock tb)
        {
            if (!string.IsNullOrEmpty(tb.Text)) return tb.Text;
            var sb = new StringBuilder();
            foreach (var inline in tb.Inlines)
                if (inline is Run r) sb.Append(r.Text);
            return sb.ToString();
        }

        private static string? CollectText(DependencyObject root)
        {
            var parts = new StringBuilder();
            void Walk(object node)
            {
                switch (node)
                {
                    case TextBlock tb: parts.Append(' ').Append(TextOfTextBlock(tb)); return;
                    case AccessText at: parts.Append(' ').Append(at.Text); return;
                    case Panel p: foreach (UIElement child in p.Children) Walk(child); return;
                    case Decorator d when d.Child != null: Walk(d.Child); return;
                    case ContentControl cc when cc.Content != null: Walk(cc.Content); return;
                    case string s: parts.Append(' ').Append(s); return;
                }
            }
            Walk(root);
            return parts.Length == 0 ? null : parts.ToString();
        }

        private static string? Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            // "__" is a literal underscore; a single "_" marks the access key.
            string s = text.Replace("__", "\u0001").Replace("_", "").Replace("\u0001", "_");
            s = string.Join(" ", s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return s.Length == 0 ? null : s;
        }
    }
}
