using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace UltraAccessibleKit
{
    /// <summary>
    /// Puts keyboard focus where the user needs it, so a screen reader starts
    /// reading in the right place and a keyboard user doesn't have to Tab around.
    /// </summary>
    /// <example>
    /// In XAML (with xmlns:kit="clr-namespace:UltraAccessibleKit;assembly=UltraAccessibleKit"):
    /// <code>&lt;TextBox kit:FocusHelper.FocusOnLoad="True" /&gt;</code>
    /// </example>
    public static class FocusHelper
    {
        /// <summary>
        /// When set to true on a control, the control gets keyboard focus as soon
        /// as it is shown — e.g. the search box of a dialog, or the first field of a form.
        /// </summary>
        public static readonly DependencyProperty FocusOnLoadProperty =
            DependencyProperty.RegisterAttached("FocusOnLoad", typeof(bool), typeof(FocusHelper),
                new PropertyMetadata(false, OnFocusOnLoadChanged));

        /// <summary>Gets <see cref="FocusOnLoadProperty"/>.</summary>
        public static bool GetFocusOnLoad(DependencyObject element) => (bool)element.GetValue(FocusOnLoadProperty);

        /// <summary>Sets <see cref="FocusOnLoadProperty"/>.</summary>
        public static void SetFocusOnLoad(DependencyObject element, bool value) => element.SetValue(FocusOnLoadProperty, value);

        private static void OnFocusOnLoadChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe || e.NewValue is not true) return;
            if (fe.IsLoaded) MoveFocusTo(fe);
            else fe.Loaded += OnLoaded;
        }

        private static void OnLoaded(object sender, RoutedEventArgs e)
        {
            var fe = (FrameworkElement)sender;
            fe.Loaded -= OnLoaded;
            MoveFocusTo(fe);
        }

        /// <summary>
        /// Moves keyboard focus to an element once the window has finished its
        /// current layout and input work, which is when focusing reliably sticks.
        /// </summary>
        public static void MoveFocusTo(IInputElement element)
        {
            if (element is not DependencyObject d) return;
            d.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (element is UIElement ui && !ui.Focusable) ui.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                else Keyboard.Focus(element);
            }));
        }

        /// <summary>Focuses the first control that can take focus inside a window or panel.</summary>
        public static void FocusFirst(UIElement container)
        {
            if (container == null) return;
            container.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
                container.MoveFocus(new TraversalRequest(FocusNavigationDirection.First))));
        }

        /// <summary>
        /// Remembers which control has focus now and returns an action that puts
        /// focus back there — e.g. before opening a dialog or rebuilding a list.
        /// </summary>
        public static Action RememberFocus()
        {
            var previous = Keyboard.FocusedElement;
            return () => { if (previous != null) MoveFocusTo(previous); };
        }
    }
}
