using System;
using System.Linq;
using System.Windows;

namespace UltraAccessibleKit.Theming
{
    public enum AppTheme
    {
        Light,
        Dark,
        Contrast
    }

    /// <summary>
    /// Applies one of the kit's shared themes (Light/Dark/Contrast) to the
    /// current application at runtime.
    ///
    /// This only applies the theme — it does not decide which one to use or
    /// remember the user's choice. Each app keeps deciding and persisting
    /// that itself (e.g. its own Settings menu / config file), same as
    /// before. This just replaces the manual ResourceDictionary swap every
    /// app had to write on its own with one shared, tested call.
    /// </summary>
    public static class ThemeManager
    {
        private const string PackUriPrefix = "pack://application:,,,/UltraAccessibleKit;component/Themes/";

        public static void Apply(AppTheme theme)
        {
            var app = Application.Current;
            if (app == null) return;

            string fileName = theme switch
            {
                AppTheme.Light => "Theme.Light.xaml",
                AppTheme.Dark => "Theme.Dark.xaml",
                AppTheme.Contrast => "Theme.Contrast.xaml",
                _ => throw new ArgumentOutOfRangeException(nameof(theme))
            };

            var dictionary = new ResourceDictionary
            {
                Source = new Uri(PackUriPrefix + fileName, UriKind.Absolute)
            };

            // Remove a previously applied Ultra theme (if any) before adding the new one,
            // so switching themes at runtime doesn't stack old brushes underneath.
            var previous = app.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source != null && d.Source.OriginalString.StartsWith(PackUriPrefix, StringComparison.Ordinal));

            if (previous != null)
                app.Resources.MergedDictionaries.Remove(previous);

            app.Resources.MergedDictionaries.Add(dictionary);
        }
    }
}
