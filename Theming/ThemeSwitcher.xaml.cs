using System;
using System.Windows;
using System.Windows.Controls;

namespace UltraAccessibleKit.Theming
{
    /// <summary>
    /// Ready-made "pick a theme" control. Drop &lt;theming:ThemeSwitcher /&gt;
    /// into an app's Settings screen and it wires itself to
    /// <see cref="ThemeManager"/>: it shows the theme in use when it opens,
    /// applies the user's choice immediately, and stays in sync if the theme is
    /// changed elsewhere.
    /// </summary>
    /// <remarks>
    /// The texts can be translated by the host app through <see cref="LabelText"/>
    /// and <see cref="SetItemTexts"/>. If the app uses <see cref="ThemeManager.Remember"/>,
    /// the choice is saved too.
    /// </remarks>
    public partial class ThemeSwitcher : UserControl
    {
        private bool _syncing;

        /// <summary>Creates the control.</summary>
        public ThemeSwitcher()
        {
            InitializeComponent();
            Loaded += (_, _) => { ThemeManager.ThemeChanged += OnThemeChanged; SelectCurrent(); };
            Unloaded += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        /// <summary>
        /// The label in front of the list. Put an underscore before the access-key
        /// letter, e.g. "_Tema:" (Alt+T). The list's screen-reader name follows it.
        /// </summary>
        public string LabelText
        {
            get => ThemeLabel.Content as string ?? "";
            set
            {
                ThemeLabel.Content = value;
                ThemeComboBox.SetValue(System.Windows.Automation.AutomationProperties.NameProperty,
                    (value ?? "").Replace("__", "\u0001").Replace("_", "").Replace("\u0001", "_").TrimEnd(':', ' '));
            }
        }

        /// <summary>Translates the four choices, e.g. for a Serbian interface.</summary>
        public void SetItemTexts(string sameAsWindows, string light, string dark, string highContrast)
        {
            ItemSystem.Content = sameAsWindows;
            ItemLight.Content = light;
            ItemDark.Content = dark;
            ItemContrast.Content = highContrast;
        }

        private void OnThemeChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(new Action(SelectCurrent));

        private void SelectCurrent()
        {
            _syncing = true;
            try
            {
                ThemeComboBox.SelectedItem = ThemeManager.CurrentTheme switch
                {
                    AppTheme.System => ItemSystem,
                    AppTheme.Dark => ItemDark,
                    AppTheme.Contrast => ItemContrast,
                    _ => ItemLight
                };
            }
            finally { _syncing = false; }
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncing) return;
            if (ThemeComboBox.SelectedItem is ComboBoxItem item &&
                item.Tag is string tag &&
                Enum.TryParse<AppTheme>(tag, out var theme) &&
                theme != ThemeManager.CurrentTheme)
            {
                ThemeManager.Apply(theme);
            }
        }
    }
}
