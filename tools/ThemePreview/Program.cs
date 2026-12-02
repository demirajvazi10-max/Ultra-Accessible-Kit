using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using UltraAccessibleKit;
using UltraAccessibleKit.Theming;

namespace ThemePreview;

public static class Program
{
    private static string _outDir = "preview";
    private static readonly StringBuilder Report = new();
    private static int _failures;

    [STAThread]
    public static int Main(string[] args)
    {
        _outDir = Path.GetFullPath(args.Length > 0 ? args[0] : "preview");
        Directory.CreateDirectory(_outDir);

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (_, _) => app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => Run(app)));
        app.Run();

        File.WriteAllText(Path.Combine(_outDir, "report.txt"), Report.ToString());
        Console.WriteLine(Report.ToString());
        return _failures == 0 ? 0 : 1;
    }

    private static void Run(Application app)
    {
        try
        {
            Bootstrap.Initialize();
            CheckLabeling();
            foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark, AppTheme.Contrast })
                RenderTheme(theme);
        }
        catch (Exception ex)
        {
            _failures++;
            Report.AppendLine("CRASH: " + ex);
        }
        finally
        {
            app.Shutdown();
        }
    }

    // ---------------------------------------------------------------- labeling

    private static void CheckLabeling()
    {
        var iconButton = new Button { Content = new Image(), ToolTip = "Open file" };
        var captioned = new Button { Content = new StackPanel { Children = { new Image(), new TextBlock { Text = "_Save all" } } } };
        var plain = new Button { Content = "Play" };
        var input = new TextBox();
        var label = new Label { Content = "_Name:", Target = input };
        var panel = new StackPanel { Children = { iconButton, captioned, plain, label, input } };

        Bootstrap.LabelTree(panel);

        Expect("icon button gets its tooltip as name", AutomationProperties.GetName(iconButton) == "Open file");
        Expect("icon + caption button gets the caption, without the access-key underscore", AutomationProperties.GetName(captioned) == "Save all");
        Expect("plain-text button is left to WPF (no fixed name)", AutomationProperties.GetName(plain) == "");
        Expect("Label with Target names its text box", AutomationProperties.GetLabeledBy(input) == label);

        plain.Content = "Pause";
        Expect("plain-text button still has no stale name after its text changes", AutomationProperties.GetName(plain) == "");

        Expect("contrast of black on white is 21:1", Math.Abs(AccessibilityAudit.ContrastRatio(Colors.Black, Colors.White) - 21) < 0.01);
    }

    private static void Expect(string what, bool ok)
    {
        if (!ok) _failures++;
        Report.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
    }

    // ---------------------------------------------------------------- rendering

    private static void RenderTheme(AppTheme theme)
    {
        ThemeManager.Apply(theme);

        var root = BuildSample(theme);
        var window = new Window
        {
            Content = root,
            Width = 1280,
            Height = 900,
            Left = -20000,
            Top = -20000,
            ShowActivated = false,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
            Title = "Preview " + theme
        };
        window.SetResourceReference(Control.BackgroundProperty, "WindowBg");
        window.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
        window.Show();
        window.UpdateLayout();
        Flush();

        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var fs = File.Create(Path.Combine(_outDir, $"theme-{theme.ToString().ToLowerInvariant()}.png")))
            encoder.Save(fs);

        RenderPopups(root, theme);

        var issues = AccessibilityAudit.Check(root);
        Report.AppendLine($"--- {theme}: {issues.Count} audit finding(s)");
        foreach (var issue in issues) Report.AppendLine("      " + issue);
        // The sample deliberately contains one unlabeled icon button with no tooltip,
        // so the audit must find at least that one.
        Expect($"{theme}: audit finds the deliberately unlabeled button", issues.Any(i => i.Problem.Contains("no text")));
        Expect($"{theme}: audit finds no contrast problem in the themed controls", !issues.Any(i => i.Problem.Contains("contrast")));

        window.Close();
    }

    private static void RenderPopups(FrameworkElement root, AppTheme theme)
    {
        string t = theme.ToString().ToLowerInvariant();

        // Context menu, opened for real (a context menu can only live in its own popup)
        var host = FindAll<Button>(root).First(b => (b.Tag as string) == "menuHost");
        var menu = host.ContextMenu!;
        menu.PlacementTarget = host;
        menu.IsOpen = true;
        Flush();
        if (menu.Items[1] is MenuItem copy) copy.Focus();   // show a highlighted item
        Flush();
        Save(menu, $"theme-{t}-context-menu.png");
        var menuIssues = AccessibilityAudit.Check(menu);
        foreach (var i in menuIssues) Report.AppendLine("      menu: " + i);
        Expect($"{theme}: context menu has no contrast problem", !menuIssues.Any(i => i.Problem.Contains("contrast")));
        menu.IsOpen = false;

        // Combo box, dropped down
        var combo = FindAll<ComboBox>(root).First(c => !c.IsEditable && c.Items.Count == 2);
        combo.IsDropDownOpen = true;
        Flush();
        if (combo.Template.FindName("PART_Popup", combo) is System.Windows.Controls.Primitives.Popup popup && popup.Child is FrameworkElement list)
        {
            Save(list, $"theme-{t}-combo-open.png");
            var comboIssues = AccessibilityAudit.Check(list);
            foreach (var i in comboIssues) Report.AppendLine("      combo: " + i);
            Expect($"{theme}: open combo box has no contrast problem", !comboIssues.Any(i => i.Problem.Contains("contrast")));
        }
        combo.IsDropDownOpen = false;
        Flush();
    }

    private static void Save(FrameworkElement element, string file)
    {
        int w = Math.Max(1, (int)Math.Ceiling(element.ActualWidth));
        int h = Math.Max(1, (int)Math.Ceiling(element.ActualHeight));
        var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var fs = File.Create(Path.Combine(_outDir, file));
        encoder.Save(fs);
    }

    private static IEnumerable<T> FindAll<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var deeper in FindAll<T>(child)) yield return deeper;
        }
    }

    private static void Flush()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static FrameworkElement BuildSample(AppTheme theme)
    {
        var grid = new Grid { Margin = new Thickness(16), Width = 1248 };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());

        var title = new TextBlock { Text = $"Ultra Accessible Kit — {theme} theme", FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10) };
        var outer = new DockPanel();
        var menu = new Menu { Items = { new MenuItem { Header = "_File" }, new MenuItem { Header = "_Edit" }, new MenuItem { Header = "_View" }, new MenuItem { Header = "_Help" } } };
        var toolbar = new ToolBarTray
        {
            ToolBars =
            {
                new ToolBar
                {
                    Items =
                    {
                        new Button { Content = "New" }, new Button { Content = "Open" }, new Separator(),
                        new ToggleButton { Content = "Bold", IsChecked = true }, new CheckBox { Content = "Loop" },
                        new ComboBox { Width = 110, ItemsSource = new[] { "100 %", "150 %" }, SelectedIndex = 0 }
                    }
                }
            }
        };
        var status = new StatusBar { Items = { new StatusBarItem { Content = "Ready. 3 files open." } } };
        DockPanel.SetDock(menu, Dock.Top);
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(status, Dock.Bottom);
        outer.Children.Add(menu);
        outer.Children.Add(toolbar);
        outer.Children.Add(status);

        // Column 1: buttons, inputs
        var c1 = Column(grid, 0);
        c1.Children.Add(title);
        c1.Children.Add(Row(new Button { Content = "Normal" }, new Button { Content = "Default", IsDefault = true }, new Button { Content = "Disabled", IsEnabled = false }));
        var apply = new Button { Content = "Apply" }; apply.SetResourceReference(Control.BackgroundProperty, "ApplyBrush"); apply.SetResourceReference(Control.ForegroundProperty, "ButtonTextBrush");
        var cancel = new Button { Content = "Cancel" }; cancel.SetResourceReference(Control.BackgroundProperty, "CancelBrush"); cancel.SetResourceReference(Control.ForegroundProperty, "ButtonTextBrush");
        c1.Children.Add(Row(apply, cancel, new ToggleButton { Content = "Toggle on", IsChecked = true }));
        c1.Children.Add(Row(new Button { Content = new Image { Width = 16, Height = 16 } })); // deliberately unlabeled
        c1.Children.Add(new Label { Content = "_Title:" });
        c1.Children.Add(new TextBox { Text = "A walk by the sea", Margin = new Thickness(0, 0, 0, 8) });
        c1.Children.Add(new PasswordBox { Password = "secret", Margin = new Thickness(0, 0, 0, 8) });
        c1.Children.Add(new ComboBox { ItemsSource = new[] { "English", "Srpski" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 8) });
        c1.Children.Add(new ComboBox { IsEditable = true, Text = "Editable combo", Margin = new Thickness(0, 0, 0, 8) });
        c1.Children.Add(new CheckBox { Content = "Describe live", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) });
        c1.Children.Add(new RadioButton { Content = "Option A", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) });
        c1.Children.Add(new RadioButton { Content = "Option B (disabled)", IsEnabled = false, Margin = new Thickness(0, 0, 0, 8) });
        c1.Children.Add(new ProgressBar { Value = 60, Height = 14, Margin = new Thickness(0, 0, 0, 8) });
        var secondary = new TextBlock { Text = "Secondary text: 3 descriptions saved." };
        secondary.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
        c1.Children.Add(secondary);

        // Column 2: tabs, lists
        var c2 = Column(grid, 1);
        var tabs = new TabControl { Height = 120, Margin = new Thickness(0, 0, 0, 10) };
        tabs.Items.Add(new TabItem { Header = "General", Content = new TextBlock { Text = "Selected tab page", Margin = new Thickness(8) }, IsSelected = true });
        tabs.Items.Add(new TabItem { Header = "Voice" });
        tabs.Items.Add(new TabItem { Header = "Keys" });
        c2.Children.Add(tabs);
        var list = new ListBox { Height = 100, ItemsSource = new[] { "intro.mp4", "chapter-1.mp4", "chapter-2.mp4", "outro.mp4" }, SelectedIndex = 1, Margin = new Thickness(0, 0, 0, 10) };
        c2.Children.Add(list);
        var gv = new GridView();
        gv.Columns.Add(new GridViewColumn { Header = "Name", DisplayMemberBinding = new System.Windows.Data.Binding("Name"), Width = 150 });
        gv.Columns.Add(new GridViewColumn { Header = "Size", DisplayMemberBinding = new System.Windows.Data.Binding("Size"), Width = 90 });
        var lv = new ListView { View = gv, Height = 110, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 10),
            ItemsSource = new ObservableCollection<Row2> { new("Ultra Video Editor", "212 MB"), new("Ultra Audio Editor", "96 MB"), new("Ultra Studio", "120 MB") } };
        c2.Children.Add(lv);
        var dg = new DataGrid { Height = 110, AutoGenerateColumns = true, IsReadOnly = true, CanUserAddRows = false,
            ItemsSource = new ObservableCollection<Row2> { new("Captions", "1.1.0"), new("Player", "1.0.1"), new("Record", "1.0.1") } };
        c2.Children.Add(dg);

        // Column 3: menus, grouping
        var c3 = Column(grid, 2);
        var menuHost = new Button { Content = "Right-click me" };
        var context = new ContextMenu();
        context.Items.Add(new MenuItem { Header = "_Cut", InputGestureText = "Ctrl+X" });
        context.Items.Add(new MenuItem { Header = "_Copy", InputGestureText = "Ctrl+C" });
        context.Items.Add(new MenuItem { Header = "Show _grid", IsCheckable = true, IsChecked = true });
        context.Items.Add(new Separator());
        var more = new MenuItem { Header = "_More" };
        more.Items.Add(new MenuItem { Header = "Nothing" });
        context.Items.Add(more);
        context.Items.Add(new MenuItem { Header = "Disabled item", IsEnabled = false });
        menuHost.ContextMenu = context;
        menuHost.Tag = "menuHost";
        c3.Children.Add(Row(menuHost));
        c3.Children.Add(new GroupBox { Header = "Group box", Content = new TextBlock { Text = "Grouped settings", Margin = new Thickness(6) }, Margin = new Thickness(0, 0, 0, 10) });
        c3.Children.Add(new Expander { Header = "Expander (open)", IsExpanded = true, Content = new TextBlock { Text = "Hidden details", Margin = new Thickness(18, 2, 0, 2) }, Margin = new Thickness(0, 0, 0, 4) });
        c3.Children.Add(new Expander { Header = "Expander (closed)", Margin = new Thickness(0, 0, 0, 10) });
        var link = new TextBlock(); link.Inlines.Add(new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("A link to the project")));
        c3.Children.Add(link);

        outer.Children.Add(grid);
        var border = new Border { Child = new StackPanel { Children = { outer } } };
        border.SetResourceReference(Border.BackgroundProperty, "WindowBg");
        return border;
    }

    private static StackPanel Column(Grid grid, int col)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        Grid.SetColumn(sp, col);
        grid.Children.Add(sp);
        return sp;
    }

    private static StackPanel Row(params UIElement[] items)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        foreach (var i in items)
        {
            if (i is FrameworkElement fe) fe.Margin = new Thickness(0, 0, 8, 0);
            sp.Children.Add(i);
        }
        return sp;
    }

    public record Row2(string Name, string Size);
}
