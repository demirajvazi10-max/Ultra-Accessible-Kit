# Ultra Accessible Kit

Shared accessibility building blocks used across the [Ultra suite](https://github.com/demirajvazi10-max) of accessible software — built by a blind developer, for accessible-first WPF apps.

Instead of every Ultra app (Video Editor, Audio Editor, Studio, Shield, Keyboard, and whatever comes next) re-solving the same accessibility problems from scratch, this kit collects the tested, working pieces in one place, versioned and distributed as a NuGet package.

## What's in v1.1.0

- **`Bootstrap.Initialize()`** — call once in `App.xaml.cs`. It then auto-fills any *missing* screen-reader name on buttons, checkboxes, expanders, etc. across every window in the app, inferred from the control's own visible text. It never overwrites a name you already set, and deliberately does not guess labels for text inputs — those still need an explicit `AutomationProperties.Name`.
- **`<theming:ThemeSwitcher />`** — a ready-made control that drops into a Settings screen and wires itself to `ThemeManager` automatically. No code-behind needed in the host app.
- **`ScreenReaderDetector`** — detects whether a screen reader (JAWS, NVDA, Windows Narrator, and others) is currently running, using the Windows-wide `SPI_GETSCREENREADER` flag with a process-name fallback. Lets an app automatically start in the right mode. No detection method is 100% reliable, so apps should still keep a manual override alongside it.
- **`Theme.Light.xaml` / `Theme.Dark.xaml` / `Theme.Contrast.xaml`** — three shared WPF themes any Ultra app can merge into its resources, including a proper high-contrast option (pure black/white, high-saturation accents).
- **`ThemeManager`** (`UltraAccessibleKit.Theming` namespace) — applies one of the three themes at runtime with a single call, instead of every app hand-rolling its own `ResourceDictionary` swap. It only applies the theme — deciding which one to use, and remembering the user's choice, stays with each app.
- **`RelayCommand` / `ViewModelBase`** — a minimal MVVM foundation (`UltraAccessibleKit.Mvvm` namespace) so buttons bind to ViewModel actions instead of code-behind click handlers, keeping controls reliably reachable and announced by screen readers.

## Using it in an app

Add the NuGet package to your app's `.csproj`:

```xml
<PackageReference Include="UltraAccessibleKit" Version="1.0.0" />
```

Detect a screen reader:

```csharp
using UltraAccessibleKit;

if (ScreenReaderDetector.IsScreenReaderActive())
{
    // start in accessible/verbose mode
}
```

Apply a theme at runtime:

```csharp
using UltraAccessibleKit.Theming;

ThemeManager.Apply(AppTheme.Dark);      // or AppTheme.Light / AppTheme.Contrast
```

Fill in missing screen-reader labels automatically (call once, e.g. in `App.xaml.cs`):

```csharp
using UltraAccessibleKit;

public App()
{
    Bootstrap.Initialize();
}
```

Drop a ready-made theme picker into a Settings screen:

```xml
<Window xmlns:theming="clr-namespace:UltraAccessibleKit.Theming;assembly=UltraAccessibleKit">
    ...
    <theming:ThemeSwitcher />
</Window>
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

## Philosophy

Every Ultra app is standalone — it works fully on its own, with its own install and its own release schedule. This kit doesn't change that: each app chooses when to adopt a new kit version, so nothing breaks across the suite when one app updates. What the kit does is make sure that when an app *does* solve accessibility, every other Ultra app can benefit from it too, instead of quietly falling behind.

## Author

Built by [Demir Ajvazi](https://github.com/demirajvazi10-max).

## License

GPL-3.0 — same as the rest of the Ultra suite (Video Editor, Audio Editor, Shield).
