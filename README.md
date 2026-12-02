# Ultra Accessible Kit

Accessibility building blocks for WPF apps that work fully from the keyboard and with screen readers, and look right for sighted users too. Used across the [Ultra suite](https://github.com/demirajvazi10-max) of accessible software, and free for anyone building an accessible Windows app.

Instead of every app re-solving the same accessibility problems from scratch, this kit collects the tested, working pieces in one place, versioned and distributed as a NuGet package.

## What's in v2.0.0

### Themes that work for everyone

- **Light, Dark and High Contrast themes** that restyle **all the standard controls**: buttons, toggle buttons, check boxes, radio buttons, text boxes, combo boxes, menus and context menus, tooltips, tabs, list boxes, list views with columns, data grids, group boxes, expanders, toolbars, status bars and progress bars.
  Earlier versions only provided the colors, so under the Dark theme several Windows controls kept their built-in light look: white text on a light menu, combo box, tab or button hover, which a sighted user could not read. Now every control draws its text on a background of the same theme.
- **A clearly visible keyboard focus**: a thick frame in the theme's focus color around the focused button, tab, list item or check box, and a highlighted border on the focused input field.
- **"Same as Windows"**: `AppTheme.System` follows Windows — High Contrast when a Windows contrast theme is on, otherwise Dark or Light according to the Windows app mode — and switches by itself when the user changes the Windows setting.
- **`ThemeManager.Remember("AppName")`** applies the theme the user chose last time and saves every change, in one line.
- **`<theming:ThemeSwitcher />`** — a ready-made theme picker for a Settings screen. It shows the theme in use when it opens, has a proper label (Alt+T), stays in sync when the theme changes elsewhere, and its texts can be translated.

### Screen readers

- **`Bootstrap.Initialize()`** — call once in `App.xaml.cs`. It fills in *missing* screen-reader names that can be read from the control itself: an icon button's tooltip, a button whose content is an icon plus a caption, and it links every `Label` that has a `Target` to that control. It checks each window when it first gets keyboard focus and each control when it gets focus, so dialogs and controls added later are covered too. It never overwrites a name you set, leaves plain-text buttons to WPF (so "Play" changing to "Pause" is still read correctly), and does not guess what an unlabeled text field is for.
- **`Announcer.Announce("Export finished")`** — makes JAWS, NVDA or Narrator say a message without moving focus. Pass `important: true` to interrupt for errors and results. An overload also writes the message into a visible status text and raises a live-region change, for sighted users and older screen readers.
- **`ScreenReaderDetector`** — detects whether a screen reader is running (the Windows-wide `SPI_GETSCREENREADER` flag, plus exact process names for JAWS, NVDA, Narrator, ZoomText/Fusion, SuperNova, Dolphin, System Access), and `GetActiveScreenReaderName()` tells which one. Exact names mean other programs such as a "Dolphin" emulator are no longer mistaken for a screen reader. No method is 100% reliable, so apps should still keep a manual override.

### Focus and checking

- **`FocusHelper`** — `kit:FocusHelper.FocusOnLoad="True"` in XAML focuses a control as soon as it is shown; `MoveFocusTo`, `FocusFirst` and `RememberFocus` cover the rest (e.g. returning focus after a dialog).
- **`AccessibilityAudit`** — a developer check of an open window: input fields without a screen-reader name, buttons with no readable text, buttons taken out of the Tab order, and text with too little contrast against its background (WCAG 4.5:1). `Bootstrap.AuditInDebugger = true` writes the findings to Visual Studio's Output window for every window you open.

### MVVM

- **`RelayCommand` / `ViewModelBase`** — a minimal MVVM foundation (`UltraAccessibleKit.Mvvm` namespace) so buttons bind to ViewModel actions instead of code-behind click handlers.

Every public class and method has XML documentation, so descriptions show up in Visual Studio's IntelliSense.

## Using it in an app

Add the NuGet package to your app's `.csproj`:

```xml
<PackageReference Include="UltraAccessibleKit" Version="2.0.0" />
```

Set everything up in `App.xaml.cs`:

```csharp
using UltraAccessibleKit;
using UltraAccessibleKit.Theming;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Bootstrap.Initialize();                    // automatic screen-reader names
        ThemeManager.Remember("MyApp");            // last theme, or "Same as Windows" the first time
    }
}
```

Use the theme's colors in your own XAML with `DynamicResource`, so they change with the theme:

```xml
<Window Background="{DynamicResource WindowBg}" Foreground="{DynamicResource TextPrimary}">
```

Available brushes: `MainWindowBg`, `WindowBg`, `PanelBg`, `PanelBg2`, `ControlBg`, `TextPrimary`, `TextSecondary`, `ButtonTextBrush`, `AccentBrush`, `ApplyBrush`, `CancelBrush`, `WarningBrush`, `PurpleBrush`, `ThemeBorderBrush`, `InputBg`, `InputBorder`, `HoverBg`, `PressedBg`, `SelectionBg`, `SelectionText`, `FocusBrush`, `DisabledText`, `PopupBg`, `HeaderBg`, `LinkBrush`. Each one exists in all three themes.

Apply a theme yourself instead:

```csharp
ThemeManager.Apply(AppTheme.Dark);      // or Light / Contrast / System
```

If your app draws all its controls itself and only wants the colors, set `ThemeManager.StyleStandardControls = false;` before the first `Apply`. A style your app defines for a control always wins over the kit's.

Say something through the screen reader:

```csharp
Announcer.Announce("Saved");                                  // polite
Announcer.Announce("Export failed: disk full", important: true);
Announcer.Announce(StatusText, "3 files found");              // also shown in a status TextBlock
```

Detect a screen reader:

```csharp
if (ScreenReaderDetector.IsScreenReaderActive())
    StartInScreenReaderMode();
string? which = ScreenReaderDetector.GetActiveScreenReaderName();   // "JAWS", "NVDA", "Narrator"...
```

Focus the first field of a dialog:

```xml
<Window xmlns:kit="clr-namespace:UltraAccessibleKit;assembly=UltraAccessibleKit">
    <TextBox kit:FocusHelper.FocusOnLoad="True" AutomationProperties.Name="Search" />
</Window>
```

Drop the theme picker into a Settings screen:

```xml
<Window xmlns:theming="clr-namespace:UltraAccessibleKit.Theming;assembly=UltraAccessibleKit">
    <theming:ThemeSwitcher x:Name="Themes" />
</Window>
```

```csharp
// Optional: translate it
Themes.LabelText = "_Tema:";
Themes.SetItemTexts("Kao Windows", "Svetla", "Tamna", "Visok kontrast");
```

Check a window while developing:

```csharp
Bootstrap.AuditInDebugger = true;                    // every window, in the Output window
foreach (var issue in AccessibilityAudit.Check(this))
    Debug.WriteLine(issue);                          // or one window on demand
```

Use the MVVM base classes:

```csharp
using UltraAccessibleKit.Mvvm;

public class MyViewModel : ViewModelBase
{
    private string _status = "";
    public string Status
    {
        get => _status;
        set => SetField(ref _status, value);
    }

    public RelayCommand DoSomethingCommand { get; }
}
```

## Upgrading from 1.x

- Apps that only call `ThemeManager.Apply` keep working; their standard controls now follow the theme too. If an app had its own fixes for light menus or combo boxes under the Dark theme, they can be removed.
- `ThemeSwitcher` now also offers "Same as Windows".
- In the Dark theme, `TextSecondary` is slightly lighter (#BBBBBB) and `ThemeBorderBrush` slightly brighter (#444444), for better contrast.

## How it looks

The standard WPF controls with the kit's themes, drawn by the preview tool on GitHub:

![Light theme: menu bar, toolbar, buttons (normal, default, disabled, Apply, Cancel, toggle), text box, password box, combo boxes, check box, radio buttons, progress bar, tabs, a list with a selected item, a list view and a data grid with column headers, a group box, expanders and a link](docs/theme-light.png)

![Dark theme: the same controls with light text on dark backgrounds; the selected list item, the selected tab and the toggle button use green](docs/theme-dark.png)

![High contrast theme: the same controls in pure black and white with yellow selection and focus](docs/theme-contrast.png)

![Dark theme context menu with Cut and Copy and their shortcuts, a checked "Show grid", a separator, a "More" submenu arrow and a disabled item](docs/theme-dark-context-menu.png)

## How it's checked

Every push builds the kit on Windows and runs a preview tool (`tools/ThemePreview`) that draws all the standard controls in the three themes, checks the automatic labeling, and runs the accessibility audit on the result, including the contrast check. The pictures and the report are kept with each GitHub Actions run (artifact "theme-preview").

## Philosophy

Every Ultra app is standalone — it works fully on its own, with its own install and its own release schedule. This kit doesn't change that: each app chooses when to adopt a new kit version, so nothing breaks across the suite when one app updates. What the kit does is make sure that when an app *does* solve accessibility, every other app can benefit from it too, instead of quietly falling behind.

## Author

Built by [Demir Ajvazi](https://github.com/demirajvazi10-max).

## License

GPL-3.0 — same as the rest of the Ultra suite.
