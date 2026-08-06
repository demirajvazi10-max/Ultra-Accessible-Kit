using System;
using System.Windows.Controls;

namespace UltraAccessibleKit.Theming
{
    /// <summary>
    /// Ready-made "pick a theme" control. Drop &lt;theming:ThemeSwitcher /&gt;
    /// anywhere in an app's Settings screen (after adding the right XAML
    /// namespace import) and it wires itself to ThemeManager — no code-behind
    /// needed in the host app.
    ///
    /// It only applies a theme when the user changes the selection; it does
    /// not apply anything on load, and does not persist the choice — that
    /// stays the host app's responsibility, same as ThemeManager itself.
    /// </summary>
    public partial class ThemeSwitcher : UserControl
    {
        public ThemeSwitcher()
        {
            InitializeComponent();
        }

        private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ThemeComboBox.SelectedItem is ComboBoxItem item &&
                item.Tag is string tag &&
                Enum.TryParse<AppTheme>(tag, out var theme))
            {
                ThemeManager.Apply(theme);
            }
        }
    }
}
