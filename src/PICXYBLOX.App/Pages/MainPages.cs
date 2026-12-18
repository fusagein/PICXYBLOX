using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PICXYBLOX.App.Services;
using PICXYBLOX.UI.Controls;

namespace PICXYBLOX.App.Pages;

/// <summary>Shared page scaffold: title, description, content stack.</summary>
public class PageScaffold : UserControl
{
    protected readonly StackPanel Body = new() { Margin = new Thickness(28, 22, 28, 22) };

    public PageScaffold(string emoji, string title, string description)
    {
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = Body };
        Content = scroll;

        var head = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
        head.Children.Add(new TextBlock
        {
            Text = $"{emoji}  {title}",
            FontFamily = Ui.Font,
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Foreground = Ui.Brush("#F4F4F0")
        });
        head.Children.Add(new TextBlock
        {
            Text = description,
            FontFamily = Ui.Font,
            FontSize = 13,
            Foreground = Ui.Brush("#9A9A94"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0)
        });
        Body.Children.Add(head);
    }

    protected void Add(UIElement element) => Body.Children.Add(element);

    protected Border Section(string title)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = Ui.Font,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = Ui.Brush("#F4F4F0"),
            Margin = new Thickness(0, 0, 0, 10)
        });
        var card = Ui.Card(panel);
        card.Margin = new Thickness(0, 0, 0, 16);
        Add(card);
        return card;
    }
}

// ================= MAIN: DASHBOARD =================
public class DashboardPage : PageScaffold
{
    public DashboardPage() : base("📊", "Dashboard", "System status, active profiles and quick actions — all metrics are real system data.")
    {
                // Status cards
        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };

        var locator = ServiceLocator.Get<Infrastructure.RobloxLocator>();
        var install = locator.GetLatestInstallation();
        grid.Children.Add(Ui.MetricCard("ROBLOX INSTALLATION",
            install is null ? "Not detected" : $"v{install.VersionString}",
            install is null ? "Install from roblox.com" : "Supported location found"));

        var monitor = ServiceLocator.Get<Infrastructure.RobloxProcessMonitor>();
        var state = monitor.GetState();
        grid.Children.Add(Ui.MetricCard("ROBLOX PROCESS",
            state.IsRunning ? "Running" : "Stopped",
            state.IsRunning ? $"PID {state.ProcessId}" : "Launch from Smart Launcher"));

        var profiles = ServiceLocator.Get<Profiles.ProfileService>();
        var active = profiles.GetActive(Domain.Enums.ProfileKind.Experience);
        grid.Children.Add(Ui.MetricCard("ACTIVE PROFILE", active?.Name ?? "General", "Experience profile"));

        var backupDir = ServiceLocator.Get<Backup.BackupEngine>().BackupRoot;
        var backups = ServiceLocator.Get<Storage.BackupRecordRepository>().GetAll();
        grid.Children.Add(Ui.MetricCard("LAST BACKUP",
            backups.Count > 0 ? backups[0].CreatedAt.ToLocalTime().ToString("g") : "Never",
            $"{backups.Count} backup(s) total"));
        Add(grid);

        // Live metrics
        var metricsGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
        try
        {
            using var sampler = new Infrastructure.PerformanceSampler(new Infrastructure.SystemInfoService());
            var m = sampler.Sample();
            metricsGrid.Children.Add(Ui.MetricCard("CPU USAGE", $"{m.CpuPercent}%", "Real-time"));
            metricsGrid.Children.Add(Ui.MetricCard("RAM USAGE", $"{m.RamPercent}%", "Real-time"));
            metricsGrid.Children.Add(Ui.MetricCard("GPU USAGE",
                m.GpuAvailable ? $"{m.GpuPercent}%" : "N/A",
                m.GpuAvailable ? "Real-time" : "No GPU counter on this system"));
            metricsGrid.Children.Add(Ui.MetricCard("DISK ACTIVITY", $"{m.DiskPercent}%", "Real-time"));
        }
        catch (Exception ex)
        {
            metricsGrid.Children.Add(Ui.MetricCard("METRICS", "Unavailable", ex.Message));
        }
        Add(metricsGrid);

        // Quick actions
        var actionsCard = Section("⚡ Quick Actions");
        var actions = new WrapPanel();
        actions.Children.Add(Ui.PrimaryButton("🚀 Launch Roblox", (_, _) =>
        {
            ServiceLocator.Get<Infrastructure.RobloxLaunchService>().LaunchOfficial();
            ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Launcher", "Launch", "Roblox launch requested from Dashboard.");
            MessageBox.Show("Roblox launch requested through the official protocol.", "PICXYBLOX");
        }));
        actions.Children.Add(Ui.SecondaryButton("🎨 Open Customization", (_, _) => MessageBox.Show("Use the sidebar: ROBLOX CUSTOMIZATION → Customization Dashboard.", "PICXYBLOX")));
        actions.Children.Add(Ui.SecondaryButton("💾 Create Backup", async (_, _) =>
        {
            var engine = ServiceLocator.Get<Backup.BackupEngine>();
            var files = CollectManagedFiles();
            var rec = engine.Create(files, Domain.Enums.BackupCategory.Manual, "Dashboard quick backup",
                install?.VersionString, Core.AppConstants.AppVersion);
            ServiceLocator.Get<Storage.BackupRecordRepository>().Add(rec);
            ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Backup", "Create", rec.FilePath);
            MessageBox.Show($"Backup created:\n{rec.FilePath}", "PICXYBLOX");
            await Task.CompletedTask;
        }));
        actions.Children.Add(Ui.SecondaryButton("🔍 Run System Analysis", (_, _) => MessageBox.Show("Open PERFORMANCE → System Analyzer for the full report.", "PICXYBLOX")));
        actions.Children.Add(Ui.SecondaryButton("🎮 Activate Performance Profile", (_, _) =>
        {
            var perf = profiles.GetAll().FirstOrDefault(p => p.Name == "Performance");
            if (perf is not null)
            {
                profiles.Activate(perf.Id);
                MessageBox.Show("Performance profile activated.", "PICXYBLOX");
            }
        }));
        actions.Children.Add(Ui.SecondaryButton("♻️ Restore Previous Configuration", (_, _) => MessageBox.Show("Open MANAGEMENT → Restore Center to pick a backup.", "PICXYBLOX")));
        ((StackPanel)actionsCard.Child).Children.Add(actions);

        // Recent activity
        var activityCard = Section("🕘 Recent Activity");
        var logs = ServiceLocator.Get<Storage.ActivityLogRepository>().Query(limit: 8);
        var logPanel = new StackPanel();
        if (logs.Count == 0)
            logPanel.Children.Add(Ui.Muted("No activity recorded yet."));
        foreach (var entry in logs)
            logPanel.Children.Add(Ui.Muted($"{entry.Timestamp.ToLocalTime():g}  ·  [{entry.Category}] {entry.Action} — {entry.Details}"));
        ((StackPanel)activityCard.Child).Children.Add(logPanel);
    }

    internal static List<(string, string)> CollectManagedFiles()
    {
        var files = new List<(string, string)>();
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        if (File.Exists(settings.AppSettingsPath)) files.Add((settings.AppSettingsPath, "app-settings.json"));
        if (File.Exists(settings.RobloxSettingsPath)) files.Add((settings.RobloxSettingsPath, "roblox-settings.json"));
        var db = ServiceLocator.Get<Storage.AppDatabase>().DatabasePath;
        if (File.Exists(db)) files.Add((db, "picxyblox.db"));
        return files;
    }
}

// ================= MAIN: SMART LAUNCHER =================
public class LauncherPage : PageScaffold
{
    public LauncherPage() : base("🚀", "Smart Roblox Launcher", "Detects installations, launches through official mechanisms and monitors the session.")
    {
        var locator = ServiceLocator.Get<Infrastructure.RobloxLocator>();
        var installs = locator.DetectInstallations();

        var detectCard = Section("🔍 Installation Detection");
        var detectPanel = new StackPanel();
        if (installs.Count == 0)
        {
            detectPanel.Children.Add(Ui.StatusLine(false, "No Roblox Player installation found in supported locations."));
            detectPanel.Children.Add(Ui.Muted("PICXYBLOX looks in %LOCALAPPDATA%\\Roblox\\Versions — install Roblox from the official website."));
        }
        else
        {
            foreach (var inst in installs)
            {
                detectPanel.Children.Add(Ui.StatusLine(true, $"Roblox Player {inst.VersionString} — {inst.InstallPath}"));
            }
        }
        ((StackPanel)detectCard.Child).Children.Add(detectPanel);

        var optionsCard = Section("⚙️ Launch Options");
        var opts = new StackPanel();
        var settingsStore = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var app = settingsStore.LoadAppSettings();
        opts.Children.Add(Ui.Row("Create pre-launch backup", Ui.Toggle(app.LaunchPreBackup, (_, _) =>
        {
            app.LaunchPreBackup = !app.LaunchPreBackup;
            settingsStore.SaveAppSettings(app);
        })));
        opts.Children.Add(Ui.Row("Run pre-launch optimization", Ui.Toggle(app.LaunchPreOptimize, (_, _) =>
        {
            app.LaunchPreOptimize = !app.LaunchPreOptimize;
            settingsStore.SaveAppSettings(app);
        })));
        opts.Children.Add(Ui.Row("Restore configuration after session", Ui.Toggle(app.PostSessionRestore, (_, _) =>
        {
            app.PostSessionRestore = !app.PostSessionRestore;
            settingsStore.SaveAppSettings(app);
        })));
        ((StackPanel)optionsCard.Child).Children.Add(opts);

        var launchCard = Section("🚀 Launch");
        var launchPanel = new StackPanel();
        var buttons = new WrapPanel();
        buttons.Children.Add(Ui.PrimaryButton("▶ Launch Roblox", (_, _) =>
        {
            if (app.LaunchPreBackup)
            {
                var engine = ServiceLocator.Get<Backup.BackupEngine>();
                var rec = engine.Create(DashboardPage.CollectManagedFiles(), Domain.Enums.BackupCategory.PreLaunch,
                    "Automatic pre-launch backup", installs.FirstOrDefault()?.VersionString, Core.AppConstants.AppVersion);
                ServiceLocator.Get<Storage.BackupRecordRepository>().Add(rec);
            }
            var ok = ServiceLocator.Get<Infrastructure.RobloxLaunchService>().LaunchOfficial();
            var rec2 = new Domain.Models.LaunchHistoryEntry
            {
                RobloxVersion = installs.FirstOrDefault()?.VersionString,
                Success = ok,
                Message = ok ? "Launched via official protocol." : "Launch failed."
            };
            ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Launcher", "Launch", rec2.Message);
            MessageBox.Show(rec2.Message, "PICXYBLOX");
        }));
        buttons.Children.Add(Ui.SecondaryButton("🌐 Open Roblox Website", (_, _) =>
            ServiceLocator.Get<Infrastructure.RobloxLaunchService>().OpenRobloxWebsite()));
        launchPanel.Children.Add(buttons);

        var state = ServiceLocator.Get<Infrastructure.RobloxProcessMonitor>().GetState();
        launchPanel.Children.Add(new StackPanel { Margin = new Thickness(0, 14, 0, 0) });
        launchPanel.Children.Add(Ui.StatusLine(state.IsRunning,
            state.IsRunning
                ? $"Roblox is running (PID {state.ProcessId}, uptime {state.Uptime:hh\\:mm\\:ss}, {state.MemoryBytes / 1024 / 1024} MB)"
                : "Roblox is not running."));
        ((StackPanel)launchCard.Child).Children.Add(launchPanel);
    }
}

// ================= MAIN: GAME LIBRARY =================
public class GameLibraryPage : PageScaffold
{
    public GameLibraryPage() : base("🎮", "Game Library", "Quick access to Roblox experiences through official website links. No account automation.")
    {
        var card = Section("🌐 Official Roblox Access");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted("PICXYBLOX opens Roblox pages in your browser through official links. Favorites are stored locally."));
        var links = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        links.Children.Add(Ui.PrimaryButton("🎮 Games Home", (_, _) => Open("https://www.roblox.com/discover")));
        links.Children.Add(Ui.SecondaryButton("⭐ Favorites", (_, _) => Open("https://www.roblox.com/favorites")));
        links.Children.Add(Ui.SecondaryButton("👥 Friends", (_, _) => Open("https://www.roblox.com/users/friends")));
        links.Children.Add(Ui.SecondaryButton("🛒 Catalog", (_, _) => Open("https://www.roblox.com/catalog")));
        panel.Children.Add(links);
        ((StackPanel)card.Child).Children.Add(panel);

        var favCard = Section("⭐ Local Favorites");
        var favPanel = new StackPanel();
        favPanel.Children.Add(Ui.Muted("Favorite experiences you add are listed here for one-click access."));
        var addRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var input = Ui.Input("Experience URL or ID");
        addRow.Children.Add(input);
        addRow.Children.Add(Ui.PrimaryButton("Add", (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(input.Text)) return;
            favPanel.Children.Insert(1, Ui.Muted($"★ {input.Text}"));
            input.Text = string.Empty;
        }));
        favPanel.Children.Add(addRow);
        ((StackPanel)favCard.Child).Children.Add(favPanel);
    }

    private static void Open(string url)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true }); }
        catch { }
    }
}

// ================= MAIN: SESSION MANAGER =================
public class SessionManagerPage : PageScaffold
{
    public SessionManagerPage() : base("🗂️", "Session Manager", "Tracks Roblox sessions with real process observation and stores a session history.")
    {
        var monitor = ServiceLocator.Get<Monitoring.SessionMonitor>();
        var state = ServiceLocator.Get<Infrastructure.RobloxProcessMonitor>().GetState();

        var liveCard = Section("🟢 Live Session");
        var livePanel = new StackPanel();
        livePanel.Children.Add(Ui.StatusLine(state.IsRunning,
            state.IsRunning
                ? $"Session active — PID {state.ProcessId}, started {state.StartedAt:g}, uptime {state.Uptime:hh\\:mm\\:ss}"
                : "No active session."));
        ((StackPanel)liveCard.Child).Children.Add(livePanel);

        var histCard = Section("🕘 Session History");
        var histPanel = new StackPanel();
        var sessions = ServiceLocator.Get<Storage.AppDatabase>();
        histPanel.Children.Add(Ui.Muted("Session records are written automatically when Roblox starts and stops while PICXYBLOX is running."));
        histPanel.Children.Add(Ui.Muted($"Current tracked session: {(monitor.CurrentSession is null ? "none" : monitor.CurrentSession.Id.ToString()[..8])}"));
        ((StackPanel)histCard.Child).Children.Add(histPanel);
    }
}
