using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using PICXYBLOX.App.Pages;
using PICXYBLOX.App.Services;
using PICXYBLOX.UI.Controls;

namespace PICXYBLOX.App.Shell;

/// <summary>Custom window chrome + sidebar navigation + content host (native WPF).</summary>
public class MainWindow : Window
{
    private readonly ContentControl _contentHost = new() { Focusable = false };
    private readonly StackPanel _navPanel = new();
    private readonly TextBlock _titleBlock = new();
    private readonly Dictionary<string, Func<UIElement>> _pages = new();

    public MainWindow()
    {
        Title = "PICXYBLOX";
        Width = 1280;
        Height = 820;
        MinWidth = 1024;
        MinHeight = 680;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.Brush("#080808");
        UseLayoutRounding = true;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // title bar
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(BuildTitleBar());
        Grid.SetRow(root.Children[^1], 0);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(248) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var sidebar = BuildSidebar();
        Grid.SetColumn(sidebar, 0);
        body.Children.Add(sidebar);

        var contentBorder = new Border
        {
            Background = Ui.Brush("#0B0B0B"),
            Child = _contentHost
        };
        Grid.SetColumn(contentBorder, 1);
        body.Children.Add(contentBorder);

        Grid.SetRow(body, 1);
        root.Children.Add(body);
        Content = root;

        RegisterPages();
        Navigate("Dashboard");

        SourceInitialized += (_, _) =>
        {
            var source = (HwndSource)PresentationSource.FromVisual(this)!;
            ServiceLocator.Get<HotkeyService>().Attach(source);
        };
    }

    // ===== TITLE BAR =====
    private UIElement BuildTitleBar()
    {
        var bar = new Border
        {
            Height = 42,
            Background = Ui.Brush("#0C0C0C"),
            BorderBrush = Ui.Brush("#1F1F1F"),
            BorderThickness = new Thickness(0, 0, 0, 1)
        };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var logo = new TextBlock
        {
            Text = "◆ PICXYBLOX",
            FontFamily = Ui.Font,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = Ui.Brush("#A78BFA"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 0, 0)
        };
        Grid.SetColumn(logo, 0);
        grid.Children.Add(logo);

        _titleBlock.Text = "Dashboard";
        _titleBlock.FontFamily = Ui.Font;
        _titleBlock.FontSize = 13;
        _titleBlock.Foreground = Ui.Brush("#9A9A94");
        _titleBlock.VerticalAlignment = VerticalAlignment.Center;
        _titleBlock.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetColumn(_titleBlock, 1);
        grid.Children.Add(_titleBlock);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(WindowButton("—", () => WindowState = WindowState.Minimized));
        buttons.Children.Add(WindowButton("▢", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized));
        buttons.Children.Add(WindowButton("✕", Close));
        Grid.SetColumn(buttons, 2);
        grid.Children.Add(buttons);

        bar.Child = grid;
        bar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2)
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            else
                DragMove();
        };
        return bar;
    }

    private Button WindowButton(string glyph, Action action)
    {
        var b = new Button
        {
            Content = glyph,
            Width = 44,
            Height = 42,
            FontSize = 12,
            Foreground = Ui.Brush("#9A9A94"),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand
        };
        b.Click += (_, _) => action();
        b.MouseEnter += (_, _) => b.Background = Ui.Brush("#1B1B1B");
        b.MouseLeave += (_, _) => b.Background = Brushes.Transparent;
        return b;
    }

    // ===== SIDEBAR =====
    private UIElement BuildSidebar()
    {
        var sidebar = new Border
        {
            Background = Ui.Brush("#0C0C0C"),
            BorderBrush = Ui.Brush("#1F1F1F"),
            BorderThickness = new Thickness(0, 0, 1, 0)
        };

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _navPanel.Margin = new Thickness(10, 12, 10, 12);

        AddNavGroup("MAIN");
        AddNavItem("📊", "Dashboard", "Dashboard");
        AddNavItem("🚀", "Smart Launcher", "SmartLauncher");
        AddNavItem("🎮", "Game Library", "GameLibrary");
        AddNavItem("🗂️", "Session Manager", "SessionManager");

        AddNavGroup("ROBLOX CUSTOMIZATION");
        AddNavItem("🎛️", "Customization Dashboard", "CustomizationDashboard");
        AddNavItem("🔤", "Font Manager", "FontManager");
        AddNavItem("🖥️", "Graphics Manager", "GraphicsManager");
        AddNavItem("🧩", "UI Customization", "UiCustomization");
        AddNavItem("🎨", "Appearance Manager", "AppearanceManager");
        AddNavItem("🔊", "Audio Manager", "AudioManager");
        AddNavItem("🗂️", "Experience Profiles", "ExperienceProfiles");
        AddNavItem("📌", "Preset Manager", "PresetManager");
        AddNavItem("📋", "Configuration Manager", "ConfigurationManager");

        AddNavGroup("PERFORMANCE");
        AddNavItem("⚡", "Performance Center", "PerformanceCenter");
        AddNavItem("📈", "FPS Monitor", "FpsMonitor");
        AddNavItem("🔍", "System Analyzer", "SystemAnalyzer");
        AddNavItem("🧙", "Optimization Engine", "OptimizationEngine");
        AddNavItem("🎮", "Gaming Mode", "GamingMode");

        AddNavGroup("MANAGEMENT");
        AddNavItem("👤", "Profile Manager", "ProfileManager");
        AddNavItem("💾", "Backup Center", "BackupCenter");
        AddNavItem("♻️", "Restore Center", "RestoreCenter");
        AddNavItem("📸", "Snapshot History", "SnapshotHistory");
        AddNavItem("⏱️", "Startup Manager", "StartupManager");

        AddNavGroup("ADVANCED");
        AddNavItem("🖼️", "Overlay Manager", "OverlayManager");
        AddNavItem("⌨️", "Hotkey Manager", "HotkeyManager");
        AddNavItem("🧩", "Extension Manager", "ExtensionManager");
        AddNavItem("☁️", "Cloud Sync", "CloudSync");
        AddNavItem("📊", "Activity Logs", "ActivityLogs");

        AddNavGroup("APPLICATION");
        AddNavItem("🎨", "Application Appearance", "AppAppearance");
        AddNavItem("⚙️", "General Settings", "GeneralSettings");
        AddNavItem("🗄️", "Storage Management", "StorageManagement");
        AddNavItem("🔄", "Update Manager", "UpdateManager");
        AddNavItem("◆", "About PICXYBLOX", "About");

        scroll.Content = _navPanel;
        sidebar.Child = scroll;
        return sidebar;
    }

    private void AddNavGroup(string name)
    {
        _navPanel.Children.Add(new TextBlock
        {
            Text = name,
            FontFamily = Ui.Font,
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = Ui.Brush("#5A5A56"),
            Margin = new Thickness(10, 14, 10, 6)
        });
    }

    private void AddNavItem(string emoji, string label, string key)
    {
        var item = new RadioButton
        {
            GroupName = "nav",
            Cursor = Cursors.Hand,
            Margin = new Thickness(0, 1, 0, 1),
            Template = BuildNavTemplate()
        };
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(new TextBlock { Text = emoji, FontSize = 13, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
        content.Children.Add(new TextBlock { Text = label, FontFamily = Ui.Font, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
        item.Content = content;
        item.Checked += (_, _) =>
        {
            if (_pages.ContainsKey(key))
            {
                _contentHost.Content = _pages[key]();
                _titleBlock.Text = label;
            }
        };
        _navPanel.Children.Add(item);
    }

    private static ControlTemplate BuildNavTemplate()
    {
        var template = new ControlTemplate(typeof(RadioButton));
        var border = new FrameworkElementFactory(typeof(Border), "Bd");
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.PaddingProperty, new Thickness(12, 8, 12, 8));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var overTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        overTrigger.Setters.Add(new Setter(Border.BackgroundProperty, Ui.Brush("#222222"), "Bd"));
        template.Triggers.Add(overTrigger);

        var checkedTrigger = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, Ui.Brush("#2A2340"), "Bd"));
        template.Triggers.Add(checkedTrigger);
        return template;
    }

    private void Navigate(string key)
    {
        if (_pages.TryGetValue(key, out var factory))
        {
            _contentHost.Content = factory();
        }
    }

    private void RegisterPages()
    {
        _pages["Dashboard"] = () => new DashboardPage();
        _pages["SmartLauncher"] = () => new LauncherPage();
        _pages["GameLibrary"] = () => new GameLibraryPage();
        _pages["SessionManager"] = () => new SessionManagerPage();
        _pages["CustomizationDashboard"] = () => new CustomizationDashboardPage();
        _pages["FontManager"] = () => new FontManagerPage();
        _pages["GraphicsManager"] = () => new GraphicsManagerPage();
        _pages["UiCustomization"] = () => new UiCustomizationPage();
        _pages["AppearanceManager"] = () => new AppearanceManagerPage();
        _pages["AudioManager"] = () => new AudioManagerPage();
        _pages["ExperienceProfiles"] = () => new ExperienceProfilesPage();
        _pages["PresetManager"] = () => new PresetManagerPage();
        _pages["ConfigurationManager"] = () => new ConfigurationManagerPage();
        _pages["PerformanceCenter"] = () => new PerformanceCenterPage();
        _pages["FpsMonitor"] = () => new FpsMonitorPage();
        _pages["SystemAnalyzer"] = () => new SystemAnalyzerPage();
        _pages["OptimizationEngine"] = () => new OptimizationPage();
        _pages["GamingMode"] = () => new GamingModePage();
        _pages["ProfileManager"] = () => new ProfileManagerPage();
        _pages["BackupCenter"] = () => new BackupCenterPage();
        _pages["RestoreCenter"] = () => new RestoreCenterPage();
        _pages["SnapshotHistory"] = () => new SnapshotHistoryPage();
        _pages["StartupManager"] = () => new StartupManagerPage();
        _pages["OverlayManager"] = () => new OverlayManagerPage();
        _pages["HotkeyManager"] = () => new HotkeyManagerPage();
        _pages["ExtensionManager"] = () => new ExtensionManagerPage();
        _pages["CloudSync"] = () => new CloudSyncPage();
        _pages["ActivityLogs"] = () => new ActivityLogsPage();
        _pages["AppAppearance"] = () => new AppAppearancePage();
        _pages["GeneralSettings"] = () => new GeneralSettingsPage();
        _pages["StorageManagement"] = () => new StorageManagementPage();
        _pages["UpdateManager"] = () => new UpdateManagerPage();
        _pages["About"] = () => new AboutPage();
    }
}

/// <summary>Overlay window: topmost, transparent to input, native layered window.</summary>
public class OverlayWindow : Window
{
    private readonly TextBlock _cpu = new();
    private readonly TextBlock _ram = new();
    private readonly TextBlock _fps = new();
    private readonly TextBlock _timer = new();
    private Services.OverlayService? _service;
    private DateTime _sessionStart = DateTime.Now;

    public OverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        Width = 220;
        Height = 128;
        Left = SystemParameters.WorkArea.Width - 240;
        Top = 20;
        ResizeMode = ResizeMode.NoResize;

        var card = new Border
        {
            Background = Ui.Brush("#E0151515"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            Child = BuildContent()
        };
        Content = card;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var ex = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE,
                ex | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
        };

        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Refresh();
        timer.Start();
    }

    public void Bind(Services.OverlayService service)
    {
        _service = service;
        _sessionStart = DateTime.Now;
    }

    private UIElement BuildContent()
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = "◆ PICXYBLOX OVERLAY", FontFamily = Ui.Font, FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Ui.Brush("#A78BFA") });
        _cpu.Text = "CPU  —"; _ram.Text = "RAM  —"; _fps.Text = "FPS  —"; _timer.Text = "Session  00:00";
        foreach (var tb in new[] { _cpu, _ram, _fps, _timer })
        {
            tb.FontFamily = Ui.Font;
            tb.FontSize = 12;
            tb.Foreground = Ui.Brush("#E3E3DC");
            tb.Margin = new Thickness(0, 3, 0, 0);
            sp.Children.Add(tb);
        }
        return sp;
    }

    private void Refresh()
    {
        var s = _service?.Settings;
        try
        {
            using var sampler = new Infrastructure.PerformanceSampler(new Infrastructure.SystemInfoService());
            var m = sampler.Sample();
            _cpu.Visibility = s?.ShowCpu != false ? Visibility.Visible : Visibility.Collapsed;
            _ram.Visibility = s?.ShowRam != false ? Visibility.Visible : Visibility.Collapsed;
            _fps.Visibility = s?.ShowFps != false ? Visibility.Visible : Visibility.Collapsed;
            _timer.Visibility = s?.ShowSessionTimer == true ? Visibility.Visible : Visibility.Collapsed;
            _cpu.Text = $"CPU  {m.CpuPercent}%";
            _ram.Text = $"RAM  {m.RamPercent}%";
            _fps.Text = m.FpsAvailable ? $"FPS  {m.Fps}" : "FPS  n/a (not measurable)";
            _timer.Text = $"Session  {(DateTime.Now - _sessionStart):hh\\:mm\\:ss}";
            Opacity = s?.Opacity ?? 0.85;
        }
        catch { /* keep overlay silent on sampling errors */ }
    }

    private static class NativeMethods
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    }
}
