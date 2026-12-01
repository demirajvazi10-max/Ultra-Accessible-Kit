using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace UltraAccessibleKit.Theming
{
    /// <summary>The themes the kit can apply.</summary>
    public enum AppTheme
    {
        /// <summary>Light backgrounds, dark text.</summary>
        Light,
        /// <summary>Dark backgrounds, light text.</summary>
        Dark,
        /// <summary>Pure black and white with bright accents, for low vision.</summary>
        Contrast,
        /// <summary>
        /// Follow Windows: High Contrast when Windows contrast themes are on,
        /// otherwise Dark or Light according to the Windows app mode. Keeps
        /// following when the user changes the Windows setting.
        /// </summary>
        System
    }

    /// <summary>
    /// Applies one of the kit's shared themes (Light / Dark / Contrast, or
    /// "same as Windows") to the current application at runtime, and themes the
    /// standard WPF controls so their text always matches their background.
    /// </summary>
    /// <remarks>
    /// <para>Deciding which theme to use stays with the app, as before. For apps
    /// that also want the choice remembered, <see cref="Remember"/> does it in
    /// one call.</para>
    /// <para>Call it after <c>InitializeComponent()</c> in App, or in
    /// <c>OnStartup</c>, so the app's own resources are already loaded.</para>
    /// </remarks>
    public static class ThemeManager
    {
        private const string PackUriPrefix = "pack://application:,,,/UltraAccessibleKit;component/Themes/";
        private const string ControlsFile = "Controls.xaml";

        private static bool _watchingSystem;
        private static string? _rememberFile;

        /// <summary>
        /// When true (the default), the standard controls (buttons, combo boxes,
        /// menus, tabs, lists, toolbars...) are drawn with the theme's colors.
        /// Set it to false before the first <see cref="Apply"/> if an app draws
        /// all its controls itself and only wants the theme brushes.
        /// </summary>
        public static bool StyleStandardControls { get; set; } = true;

        /// <summary>The theme the user chose (may be <see cref="AppTheme.System"/>).</summary>
        public static AppTheme CurrentTheme { get; private set; } = AppTheme.Light;

        /// <summary>
        /// The theme actually on screen: the same as <see cref="CurrentTheme"/>,
        /// except that <see cref="AppTheme.System"/> is resolved to Light, Dark or Contrast.
        /// </summary>
        public static AppTheme EffectiveTheme { get; private set; } = AppTheme.Light;

        /// <summary>Raised after a theme has been applied, including when "System" follows a Windows change.</summary>
        public static event EventHandler? ThemeChanged;

        /// <summary>Applies a theme to the whole application.</summary>
        public static void Apply(AppTheme theme)
        {
            var app = Application.Current;
            if (app == null) return;

            CurrentTheme = theme;
            AppTheme effective = theme == AppTheme.System ? GetWindowsTheme() : theme;

            if (theme == AppTheme.System) StartWatchingSystem();

            string fileName = effective switch
            {
                AppTheme.Light => "Theme.Light.xaml",
                AppTheme.Dark => "Theme.Dark.xaml",
                AppTheme.Contrast => "Theme.Contrast.xaml",
                _ => throw new ArgumentOutOfRangeException(nameof(theme))
            };

            var merged = app.Resources.MergedDictionaries;

            // Remove the previously applied Ultra color theme (if any), so switching
            // at runtime doesn't stack old brushes underneath. The controls dictionary
            // stays: it only refers to the brushes, so it picks up the new ones.
            foreach (var old in merged.Where(d => IsKitDictionary(d) && !IsControls(d)).ToList())
                merged.Remove(old);

            // Added at the end, as in earlier versions, so the theme's colors win
            // over same-named brushes in dictionaries the app merged before.
            merged.Add(new ResourceDictionary { Source = new Uri(PackUriPrefix + fileName, UriKind.Absolute) });

            if (StyleStandardControls && !merged.Any(IsControls))
                merged.Add(new ResourceDictionary { Source = new Uri(PackUriPrefix + ControlsFile, UriKind.Absolute) });

            EffectiveTheme = effective;
            Save();
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>
        /// Applies the theme the user picked last time in this app (or
        /// <paramref name="defaultTheme"/> the first time), and from then on saves
        /// every change automatically. The choice is kept in
        /// <c>%LOCALAPPDATA%\&lt;appName&gt;\theme.txt</c>.
        /// </summary>
        /// <param name="appName">A folder name for the app, e.g. "UltraPlayer".</param>
        /// <param name="defaultTheme">Used when nothing was saved yet.</param>
        public static AppTheme Remember(string appName, AppTheme defaultTheme = AppTheme.System)
        {
            if (string.IsNullOrWhiteSpace(appName)) throw new ArgumentException("An app name is needed.", nameof(appName));

            _rememberFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), appName, "theme.txt");

            AppTheme theme = defaultTheme;
            try
            {
                if (File.Exists(_rememberFile) &&
                    Enum.TryParse(File.ReadAllText(_rememberFile).Trim(), out AppTheme saved) &&
                    Enum.IsDefined(typeof(AppTheme), saved))
                    theme = saved;
            }
            catch { /* unreadable file: use the default */ }

            Apply(theme);
            return theme;
        }

        /// <summary>
        /// The theme Windows itself is using: Contrast when a Windows contrast
        /// theme is on, otherwise Dark or Light according to the Windows app mode.
        /// </summary>
        public static AppTheme GetWindowsTheme()
        {
            if (SystemParameters.HighContrast) return AppTheme.Contrast;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key?.GetValue("AppsUseLightTheme") is int light && light == 0) return AppTheme.Dark;
            }
            catch { /* no access to the registry: fall back to Light */ }
            return AppTheme.Light;
        }

        private static void Save()
        {
            if (_rememberFile == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_rememberFile)!);
                File.WriteAllText(_rememberFile, CurrentTheme.ToString());
            }
            catch { /* saving is a convenience; never crash the app over it */ }
        }

        private static void StartWatchingSystem()
        {
            if (_watchingSystem) return;
            _watchingSystem = true;

            SystemParameters.StaticPropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SystemParameters.HighContrast)) OnWindowsThemeChanged();
            };
            try
            {
                SystemEvents.UserPreferenceChanged += (_, e) =>
                {
                    if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color)
                        OnWindowsThemeChanged();
                };
            }
            catch { /* SystemEvents can be unavailable in some hosts */ }
        }

        private static void OnWindowsThemeChanged()
        {
            var app = Application.Current;
            if (app == null || CurrentTheme != AppTheme.System) return;
            app.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (CurrentTheme == AppTheme.System && GetWindowsTheme() != EffectiveTheme)
                    Apply(AppTheme.System);
            }));
        }

        private static bool IsKitDictionary(ResourceDictionary d) =>
            d.Source != null && d.Source.OriginalString.StartsWith(PackUriPrefix, StringComparison.OrdinalIgnoreCase);

        private static bool IsControls(ResourceDictionary d) =>
            IsKitDictionary(d) && d.Source!.OriginalString.EndsWith(ControlsFile, StringComparison.OrdinalIgnoreCase);
    }
}
