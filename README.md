# Ultra Accessible Kit

Shared accessibility building blocks used across the [Ultra suite](https://github.com/demirajvazi10-max) of accessible software — built by a blind developer, for accessible-first WPF apps.

Instead of every Ultra app (Video Editor, Audio Editor, Studio, Shield, Keyboard, and whatever comes next) re-solving the same accessibility problems from scratch, this kit collects the tested, working pieces in one place, versioned and distributed as a NuGet package.

## What's in v1.0.0

- **`ScreenReaderDetector`** — detects whether a screen reader (JAWS, NVDA, Windows Narrator, and others) is currently running, using the Windows-wide `SPI_GETSCREENREADER` flag with a process-name fallback. Lets an app automatically start in the right mode. No detection method is 100% reliable, so apps should still keep a manual override alongside it.
- **`Theme.Contrast.xaml`** — a shared high-contrast WPF theme (pure black backgrounds, pure white text, high-saturation accent colors) that any Ultra app can merge into its resources.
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

Merge the high-contrast theme into your app's resources:

```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="pack://application:,,,/UltraAccessibleKit;component/Themes/Theme.Contrast.xaml" />
</ResourceDictionary.MergedDictionaries>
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
