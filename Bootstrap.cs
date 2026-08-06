using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace UltraAccessibleKit
{
    /// <summary>
    /// One-call setup for the "silent" part of the kit: things that make an
    /// app more accessible without adding anything visible or requiring the
    /// developer to touch existing XAML.
    ///
    /// Call Bootstrap.Initialize() once, early in App.xaml.cs (e.g. in the
    /// constructor or OnStartup). It then watches every window as it loads
    /// and fills in any missing screen-reader name it can safely infer.
    ///
    /// "Safely infer" is deliberately narrow: it only fills a *missing*
    /// AutomationProperties.Name from a control's own visible text (a
    /// Button's Content, an Expander's Header, etc.). It never overwrites a
    /// name the developer already set, and it deliberately does NOT try to
    /// guess labels for text inputs (TextBox/PasswordBox) — there's no
    /// reliable way to infer what a blank input field is for, and a wrong
    /// guess there is worse than no guess. Those still need an explicit
    /// AutomationProperties.Name in the app, same as before.
    /// </summary>
    public static class Bootstrap
    {
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            EventManager.RegisterClassHandler(
                typeof(Window),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnWindowLoaded));
        }

        private static void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is DependencyObject root)
                AutoLabel(root);
        }

        private static void AutoLabel(DependencyObject parent)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                TryAssignName(child);
                AutoLabel(child);
            }
        }

        private static void TryAssignName(DependencyObject element)
        {
            if (element is not UIElement) return;

            // Never overwrite a name the developer already set on purpose.
            string existing = AutomationProperties.GetName(element);
            if (!string.IsNullOrWhiteSpace(existing)) return;

            string? text = element switch
            {
                ButtonBase b when b.Content is string s => s,
                HeaderedContentControl h when h.Header is string s => s,
                HeaderedItemsControl h when h.Header is string s => s,
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(text))
                AutomationProperties.SetName(element, text!.Trim());
        }
    }
}
