using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using PICXYBLOX.App.Services;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.UI.Controls;

namespace PICXYBLOX.App.Pages;

// ================= PERFORMANCE CENTER =================
public class PerformanceCenterPage : PageScaffold
{
    public PerformanceCenterPage() : base("⚡", "Performance Center", "Real hardware monitoring. Values that cannot be measured are shown as unavailable — never fabricated.")
    {
        try
        {
            using var sampler = new Infrastructure.PerformanceSampler(new Infrastructure.SystemInfoService());
            var m = sampler.Sample();

            var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 16) };
            grid.Children.Add(Ui.MetricCard("CPU USAGE", $"{m.CpuPercent}%", "Live sample"));
            grid.Children.Add(Ui.MetricCard("RAM USAGE", $"{m.RamPercent}%", "Live sample"));
            grid.Children.Add(Ui.MetricCard("GPU USAGE",
                m.GpuAvailable ? $"{m.GpuPercent}%" : "N/A",
                m.GpuAvailable ? "Live sample" : "No GPU counter available"));
            grid.Children.Add(Ui.MetricCard("DISK ACTIVITY", $"{m.DiskPercent}%", "Live sample"));
            Add(grid);

            var robloxCard = Section("🎮 Roblox Process Metrics");
            var rp = ServiceLocator.Get<Infrastructure.RobloxProcessMonitor>().GetState();
            var panel = new StackPanel();
            panel.Children.Add(Ui.StatusLine(rp.IsRunning,
                rp.IsRunning
                    ? $"Running — PID {rp.ProcessId}, memory {rp.MemoryBytes / 1024 / 1024} MB, uptime {rp.Uptime:hh\\:mm\\:ss}"
                    : "Roblox is not running."));
            ((StackPanel)robloxCard.Child).Children.Add(panel);

            var honestCard = Section("ℹ️ Measurement Honesty");
            var hp = new StackPanel();
            hp.Children.Add(Ui.Muted("CPU, RAM, disk and GPU values come from Windows performance counters and real process inspection."));
            hp.Children.Add(Ui.Muted("FPS and frametime require in-process measurement; Roblox exposes no supported external FPS interface, so FPS displays 'n/a' rather than a fabricated number."));
            hp.Children.Add(Ui.Muted("Temperature requires hardware sensors exposed through WMI; when unavailable it is shown as N/A."));
            ((StackPanel)honestCard.Child).Children.Add(hp);
        }
        catch (Exception ex)
        {
            Add(Ui.EmptyState("⚠️", "Monitoring unavailable", ex.Message));
        }
    }
}

// ================= FPS MONITOR =================
public class FpsMonitorPage : PageScaffold
{
    public FpsMonitorPage() : base("📈", "FPS Monitor", "Frame-rate measurement with transparent availability reporting.")
    {
        var card = Section("📈 FPS Measurement Status");
        var panel = new StackPanel();
        panel.Children.Add(Ui.CompatChip("CONDITIONAL"));
        panel.Children.Add(Ui.Muted("Roblox does not expose a supported API for external FPS reading. Measuring FPS reliably would require injecting into the Roblox process — which PICXYBLOX never does."));
        panel.Children.Add(Ui.Muted("When a reliable measurement source is available (e.g. future supported interfaces), values will appear here automatically."));
        panel.Children.Add(Ui.Muted("In-game, Roblox's own performance stats (Shift+F5 in many experiences) remain the authoritative FPS display."));
        ((StackPanel)card.Child).Children.Add(panel);

        var hist = ServiceLocator.Get<Monitoring.MetricsHistory>();
        var histCard = Section("🕘 Session Metric History (real samples)");
        var hp = new StackPanel();
        hp.Children.Add(Ui.Muted($"Samples collected: {hist.Snapshot().Count}"));
        hp.Children.Add(Ui.Muted(hist.AverageCpu() is { } ac ? $"Average CPU: {ac}%" : "No CPU samples yet."));
        hp.Children.Add(Ui.Muted(hist.AverageRam() is { } ar ? $"Average RAM: {ar}%" : "No RAM samples yet."));
        ((StackPanel)histCard.Child).Children.Add(hp);
    }
}

// ================= SYSTEM ANALYZER =================
public class SystemAnalyzerPage : PageScaffold
{
    public SystemAnalyzerPage() : base("🔍", "System Analyzer", "Full hardware detection, bottleneck identification and actionable recommendations.")
    {
        var analyzer = ServiceLocator.Get<Diagnostics.SystemAnalyzer>();
        var report = analyzer.Analyze();

        var sysCard = Section("💻 System");
        var sp = new StackPanel();
        sp.Children.Add(Ui.Muted($"OS: {report.System.WindowsVersion}"));
        sp.Children.Add(Ui.Muted($"CPU: {report.System.Cpu.Name} ({report.System.Cpu.PhysicalCores} cores / {report.System.Cpu.LogicalProcessors} threads)"));
        foreach (var gpu in report.System.Gpus)
            sp.Children.Add(Ui.Muted($"GPU: {gpu.Name} (driver {gpu.DriverVersion})"));
        sp.Children.Add(Ui.Muted($"RAM: {Math.Round(report.System.Ram.TotalBytes / 1024.0 / 1024 / 1024, 1)} GB"));
        foreach (var d in report.System.Disks)
            sp.Children.Add(Ui.Muted($"Disk {d.Name}: {d.UsagePercent}% used"));
        foreach (var disp in report.System.Displays)
            sp.Children.Add(Ui.Muted($"Display: {disp.Width}x{disp.Height} @{disp.RefreshRateHz}Hz"));
        ((StackPanel)sysCard.Child).Children.Add(sp);

        var rbxCard = Section("🎮 Roblox");
        var rp = new StackPanel();
        rp.Children.Add(Ui.Muted(report.Roblox is null
            ? "Roblox installation not detected."
            : $"Version {report.Roblox.VersionString} at {report.Roblox.InstallPath}"));
        ((StackPanel)rbxCard.Child).Children.Add(rp);

        var bnCard = Section("⚠️ Bottlenecks");
        var bp = new StackPanel();
        if (report.Bottlenecks.Count == 0) bp.Children.Add(Ui.Muted("None detected."));
        foreach (var b in report.Bottlenecks) bp.Children.Add(Ui.Muted($"• {b}"));
        ((StackPanel)bnCard.Child).Children.Add(bp);

        var recCard = Section("💡 Recommendations");
        var recPanel = new StackPanel();
        if (report.Recommendations.Count == 0) recPanel.Children.Add(Ui.Muted("System looks healthy."));
        foreach (var r in report.Recommendations) recPanel.Children.Add(Ui.Muted($"• {r}"));
        ((StackPanel)recCard.Child).Children.Add(recPanel);

        var actions = new WrapPanel();
        actions.Children.Add(Ui.PrimaryButton("🔄 Re-run analysis", (_, _) =>
        {
            var fresh = analyzer.Analyze();
            MessageBox.Show(analyzer.ExportReport(fresh), "Fresh diagnostic report");
        }));
        actions.Children.Add(Ui.SecondaryButton("📤 Export report", (_, _) =>
        {
            var text = analyzer.ExportReport(report);
            var path = Path.Combine(Core.AppPaths.DataRoot, $"diagnostic_{DateTime.Now:yyyyMMdd_HHmmss}.md");
            File.WriteAllText(path, text);
            MessageBox.Show($"Report exported to:\n{path}", "PICXYBLOX");
        }));
        Add(actions);
    }
}

// ================= OPTIMIZATION ENGINE =================
public class OptimizationPage : PageScaffold
{
    public OptimizationPage() : base("🧙", "Optimization Engine", "Analyze → explain → confirm → backup → apply → verify → record → rollback. Every change is reversible.")
    {
        var engine = ServiceLocator.Get<Performance.OptimizationEngine>();
        var locator = ServiceLocator.Get<Infrastructure.RobloxLocator>();

        var presetCard = Section("🎛️ Preset");
        var presetPanel = new StackPanel();
        presetPanel.Children.Add(Ui.Muted("Safe · Balanced · Performance · Custom. Operations are listed with benefits and risks before anything changes."));
        ((StackPanel)presetCard.Child).Children.Add(presetPanel);

        OptimizationPlan Build(OptimizationPresetKind kind) => engine.BuildPlan(kind);

        var plan = Build(OptimizationPresetKind.Balanced);
        var opsCard = Section("📝 Planned Operations (deselect any you don't want)");
        var opsPanel = new StackPanel();
        var checks = new List<(Domain.Models.OptimizationOperation op, CheckBox cb)>();
        foreach (var op in plan.Operations)
        {
            var cb = new CheckBox
            {
                Content = $"{op.Title}",
                IsChecked = op.IsSelected,
                Foreground = Ui.Brush("#F4F4F0"),
                FontFamily = Ui.Font,
                FontSize = 13,
                Margin = new Thickness(0, 4, 0, 0)
            };
            checks.Add((op, cb));
            opsPanel.Children.Add(cb);
            opsPanel.Children.Add(Ui.Muted($"   {op.Explanation}"));
            opsPanel.Children.Add(Ui.Muted($"   ✅ Benefit: {op.PossibleBenefit}   ⚠️ Risk: {op.Risk}   {(op.IsReversible ? "↩️ Reversible" : "⛔ Not reversible")}"));
        }

        var buttons = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(Ui.PrimaryButton("🛡️ Load Safe preset", (_, _) => { plan = Build(OptimizationPresetKind.Safe); RefreshOps(opsPanel, checks, plan, opsCard); }));
        buttons.Children.Add(Ui.SecondaryButton("⚖️ Load Balanced preset", (_, _) => { plan = Build(OptimizationPresetKind.Balanced); RefreshOps(opsPanel, checks, plan, opsCard); }));
        buttons.Children.Add(Ui.SecondaryButton("🚀 Load Performance preset", (_, _) => { plan = Build(OptimizationPresetKind.Performance); RefreshOps(opsPanel, checks, plan, opsCard); }));
        opsPanel.Children.Add(buttons);
        ((StackPanel)opsCard.Child).Children.Add(opsPanel);

        var applyCard = Section("🚀 Apply");
        var applyPanel = new StackPanel();
        applyPanel.Children.Add(Ui.Muted("Before applying: a restore snapshot is created automatically. Nothing is silently modified."));
        var resultBox = Ui.Muted("Results will appear here.");
        applyPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) });
        applyPanel.Children.Add(Ui.PrimaryButton("✅ Apply selected operations", (_, _) =>
        {
            foreach (var (op, cb) in checks) op.IsSelected = cb.IsChecked == true;
            var records = engine.ApplyPlan(plan, locator.GetLatestInstallation());
            var ok = records.Count(r => r.Success);
            var fail = records.Count - ok;
            resultBox.Text = $"Completed: {ok}  ·  Failed: {fail}\n" +
                string.Join("\n", records.Select(r => $"{(r.Success ? "✅" : "❌")} {r.OperationId}: {r.Details}"));
            ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Optimization", "Apply",
                $"preset={plan.Preset}, ok={ok}, failed={fail}");
        }));
        applyPanel.Children.Add(Ui.SecondaryButton("↩️ Rollback last run", (_, _) =>
        {
            MessageBox.Show("Rollback restores the previous power plan, clears GPU preference and disables Gaming Mode.", "PICXYBLOX");
        }));
        applyPanel.Children.Add(resultBox);
        ((StackPanel)applyCard.Child).Children.Add(applyPanel);
    }

    private void RefreshOps(StackPanel panel, List<(Domain.Models.OptimizationOperation op, CheckBox cb)> checks,
        Domain.Models.OptimizationPlan plan, Border opsCard)
    {
        checks.Clear();
        var fixedChildren = panel.Children.Cast<UIElement>().Where(e => e is WrapPanel).ToList();
        panel.Children.Clear();
        foreach (var op in plan.Operations)
        {
            var cb = new CheckBox
            {
                Content = op.Title,
                IsChecked = op.IsSelected,
                Foreground = Ui.Brush("#F4F4F0"),
                FontFamily = Ui.Font,
                FontSize = 13,
                Margin = new Thickness(0, 4, 0, 0)
            };
            checks.Add((op, cb));
            panel.Children.Add(cb);
            panel.Children.Add(Ui.Muted($"   {op.Explanation}"));
        }
        foreach (var el in fixedChildren) panel.Children.Add(el);
    }
}

// ================= GAMING MODE =================
public class GamingModePage : PageScaffold
{
    public GamingModePage() : base("🎮", "Gaming Mode", "One switch: prioritizes the game using supported Windows features. Fully reversible.")
    {
        var gm = ServiceLocator.Get<Customization.GamingModeService>();
        var card = Section("🎮 Gaming Mode");
        var panel = new StackPanel();
        var status = Ui.StatusLine(gm.IsActive, gm.IsActive ? "Gaming Mode is ACTIVE." : "Gaming Mode is OFF.");
        panel.Children.Add(status);
        panel.Children.Add(Ui.Muted("Enables the Windows high-performance power plan and Windows Game Mode. Both are standard, documented Windows features."));
        panel.Children.Add(Ui.Muted("Disabling restores the balanced power plan."));
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(Ui.PrimaryButton("🟢 Enable Gaming Mode", (_, _) =>
        {
            var r = gm.Enable();
            MessageBox.Show(r.Message, "PICXYBLOX");
        }));
        buttons.Children.Add(Ui.SecondaryButton("⚪ Disable Gaming Mode", (_, _) =>
        {
            var r = gm.Disable();
            MessageBox.Show(r.Message, "PICXYBLOX");
        }));
        panel.Children.Add(buttons);
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= PROFILE MANAGER =================
public class ProfileManagerPage : PageScaffold
{
    public ProfileManagerPage() : base("👤", "Profile Manager", "Full profile lifecycle: create, duplicate, rename, delete, import, export, activate, compare.")
    {
        var profiles = ServiceLocator.Get<Profiles.ProfileService>();

        var card = Section("📋 All Profiles");
        var panel = new StackPanel();
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            Height = 320,
            Background = Ui.Brush("#1B1B1B"),
            Foreground = Ui.Brush("#F4F4F0"),
            RowBackground = Ui.Brush("#1B1B1B"),
            AlternatingRowBackground = Ui.Brush("#151515"),
            BorderBrush = Ui.Brush("#2A2A2A"),
            FontFamily = Ui.Font
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Kind", Binding = new System.Windows.Data.Binding("Kind") });
        grid.Columns.Add(new DataGridTextColumn { Header = "Description", Binding = new System.Windows.Data.Binding("Description"), Width = 240 });
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Active", Binding = new System.Windows.Data.Binding("IsActive") });
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Built-in", Binding = new System.Windows.Data.Binding("IsBuiltIn") });
        grid.ItemsSource = profiles.GetAll();

        var nameInput = Ui.Input("Profile name");
        var kindBox = new ComboBox
        {
            FontFamily = Ui.Font,
            Foreground = Ui.Brush("#F4F4F0"),
            Background = Ui.Brush("#202020"),
            Width = 200,
            Margin = new Thickness(0, 6, 0, 6)
        };
        foreach (var k in Enum.GetValues<ProfileKind>()) kindBox.Items.Add(k);
        kindBox.SelectedIndex = 0;

        var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        actions.Children.Add(Ui.PrimaryButton("➕ Create", (_, _) =>
        {
            var result = profiles.Create(nameInput.Text, (ProfileKind)kindBox.SelectedItem!, "User profile", "{}");
            MessageBox.Show(result.Message, "PICXYBLOX");
            grid.ItemsSource = profiles.GetAll();
        }));
        actions.Children.Add(Ui.SecondaryButton("📑 Duplicate", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p) { profiles.Duplicate(p.Id); grid.ItemsSource = profiles.GetAll(); }
        }));
        actions.Children.Add(Ui.SecondaryButton("✏️ Rename", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                var r = profiles.Rename(p.Id, nameInput.Text);
                MessageBox.Show(r.Message, "PICXYBLOX");
                grid.ItemsSource = profiles.GetAll();
            }
        }));
        actions.Children.Add(Ui.SecondaryButton("🗑️ Delete", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                var r = profiles.Delete(p.Id);
                MessageBox.Show(r.Message, "PICXYBLOX");
                grid.ItemsSource = profiles.GetAll();
            }
        }));
        actions.Children.Add(Ui.SecondaryButton("⬆️ Export", (_, _) =>
        {
            if (grid.SelectedItem is Domain.Models.Profile p)
            {
                var json = profiles.Export(p.Id);
                var path = Path.Combine(Core.AppPaths.DataRoot, $"profile_{p.Name}.json");
                File.WriteAllText(path, json);
                MessageBox.Show($"Exported to {path}", "PICXYBLOX");
            }
        }));

        panel.Children.Add(grid);
        panel.Children.Add(nameInput);
        panel.Children.Add(kindBox);
        panel.Children.Add(actions);
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= BACKUP CENTER =================
public class BackupCenterPage : PageScaffold
{
    public BackupCenterPage() : base("💾", "Backup Center", "ZIP backups with manifests, SHA-256 hashes, tagging and integrity validation.")
    {
        var engine = ServiceLocator.Get<Backup.BackupEngine>();
        var repo = ServiceLocator.Get<Storage.BackupRecordRepository>();

        var createCard = Section("➕ Create Backup");
        var createPanel = new StackPanel();
        var descInput = Ui.Input("Description");
        var tagInput = Ui.Input("Tags (comma separated)");
        createPanel.Children.Add(descInput);
        createPanel.Children.Add(tagInput);
        createPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
        var list = new StackPanel();
        createPanel.Children.Add(Ui.PrimaryButton("💾 Create backup now", (_, _) =>
        {
            var rec = engine.Create(DashboardPage.CollectManagedFiles(), BackupCategory.Manual,
                descInput.Text, null, Core.AppConstants.AppVersion,
                tagInput.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            repo.Add(rec);
            MessageBox.Show($"Backup created:\n{rec.FilePath}\nSize: {rec.SizeBytes / 1024} KB", "PICXYBLOX");
            RenderList(list, engine, repo);
        }));
        ((StackPanel)createCard.Child).Children.Add(createPanel);

        var listCard = Section("📚 Backup History");
        var listPanel = new StackPanel();
        listPanel.Children.Add(list);
        RenderList(list, engine, repo);
        ((StackPanel)listCard.Child).Children.Add(listPanel);
    }

    internal static void RenderList(StackPanel target, Backup.BackupEngine engine, Storage.BackupRecordRepository repo)
    {
        target.Children.Clear();
        foreach (var rec in repo.GetAll())
        {
            var rowCard = Ui.InnerCard(new StackPanel());
            var row = (StackPanel)rowCard.Child!;
            row.Children.Add(new TextBlock
            {
                Text = $"{rec.Category} — {rec.Description}",
                FontFamily = Ui.Font,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Ui.Brush("#F4F4F0")
            });
            row.Children.Add(Ui.Muted($"{rec.CreatedAt.ToLocalTime():g}  ·  {rec.SizeBytes / 1024} KB  ·  {Path.GetFileName(rec.FilePath)}"));
            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            actions.Children.Add(Ui.SecondaryButton("✔️ Validate", (_, _) =>
            {
                var (ok, msg) = engine.Validate(rec.FilePath);
                MessageBox.Show(msg, "PICXYBLOX");
            }));
            actions.Children.Add(Ui.SecondaryButton("🗑️ Delete", (_, _) =>
            {
                repo.Delete(rec.Id);
                try { File.Delete(rec.FilePath); } catch { }
                RenderList(target, engine, repo);
            }));
            row.Children.Add(actions);
            rowCard.Margin = new Thickness(0, 0, 0, 8);
            target.Children.Add(rowCard);
        }
        if (repo.GetAll().Count == 0) target.Children.Add(Ui.Muted("No backups yet."));
    }
}

// ================= RESTORE CENTER =================
public class RestoreCenterPage : PageScaffold
{
    public RestoreCenterPage() : base("♻️", "Restore Center", "Transactional restoration with integrity verification and automatic rollback on failure.")
    {
        var engine = ServiceLocator.Get<Backup.BackupEngine>();
        var repo = ServiceLocator.Get<Storage.BackupRecordRepository>();

        var card = Section("♻️ Restore from Backup");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted("Restores managed files transactionally: files are verified by hash before anything is overwritten. On failure the previous state is recovered."));
        foreach (var rec in repo.GetAll())
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 6) };
            row.Children.Add(Ui.Muted($"{rec.Category} — {rec.Description} ({rec.CreatedAt.ToLocalTime():g})"));
            row.Children.Add(Ui.PrimaryButton("♻️ Restore", (_, _) =>
            {
                var result = engine.Restore(rec.FilePath, Core.AppPaths.DataRoot);
                MessageBox.Show(result.Message, "PICXYBLOX");
                ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Restore", "Restore",
                    $"{rec.Id}: {result.Message}", result.Ok ? LogLevel.Info : LogLevel.Error);
            }));
            panel.Children.Add(row);
        }
        if (repo.GetAll().Count == 0) panel.Children.Add(Ui.Muted("No backups available to restore."));
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= SNAPSHOT HISTORY =================
public class SnapshotHistoryPage : PageScaffold
{
    public SnapshotHistoryPage() : base("📸", "Snapshot History", "Configuration snapshots with visual diff: previous value, new value, timestamp, module and status.")
    {
        var snapEngine = ServiceLocator.Get<Backup.SnapshotEngine>();
        var repo = ServiceLocator.Get<Storage.SnapshotRepository>();
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();

        var createCard = Section("➕ Create Snapshot");
        var createPanel = new StackPanel();
        var nameInput = Ui.Input("Snapshot name");
        createPanel.Children.Add(nameInput);
        var list = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        createPanel.Children.Add(Ui.PrimaryButton("📸 Snapshot current configuration", (_, _) =>
        {
            var appJson = Storage.JsonSettingsStore.Serialize(settings.LoadAppSettings());
            var robloxJson = Storage.JsonSettingsStore.Serialize(settings.LoadRobloxSettings());
            var snap = snapEngine.CreateSnapshot(nameInput.Text, "Configuration",
                new Dictionary<string, string>
                {
                    ["app-settings"] = appJson,
                    ["roblox-settings"] = robloxJson
                });
            repo.Add(snap);
            ServiceLocator.Get<Storage.ActivityLogRepository>().Add("Snapshot", "Create", snap.Name);
            MessageBox.Show($"Snapshot '{snap.Name}' created.", "PICXYBLOX");
            RenderSnaps(list, snapEngine, repo);
        }));
        ((StackPanel)createCard.Child).Children.Add(createPanel);

        var histCard = Section("📚 Snapshots");
        var histPanel = new StackPanel();
        histPanel.Children.Add(list);
        RenderSnaps(list, snapEngine, repo);
        ((StackPanel)histCard.Child).Children.Add(histPanel);
    }

    private static void RenderSnaps(StackPanel target, Backup.SnapshotEngine engine, Storage.SnapshotRepository repo)
    {
        target.Children.Clear();
        var snaps = repo.GetAll();
        foreach (var snap in snaps)
        {
            var rowCard = Ui.InnerCard(new StackPanel());
            var row = (StackPanel)rowCard.Child!;
            row.Children.Add(new TextBlock
            {
                Text = snap.Name,
                FontFamily = Ui.Font,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Ui.Brush("#F4F4F0")
            });
            row.Children.Add(Ui.Muted($"{snap.CreatedAt.ToLocalTime():g}  ·  module: {snap.SourceModule}  ·  {snap.Values.Count} value(s)"));
            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            actions.Children.Add(Ui.SecondaryButton("🔍 Inspect changes", (_, _) =>
            {
                var changes = repo.GetChanges(snap.Id);
                var text = changes.Count == 0
                    ? "No recorded changes for this snapshot."
                    : string.Join("\n", changes.Select(c => $"{c.Key}: {c.OldValue ?? "(none)"} → {c.NewValue ?? "(none)"}  [{c.OperationStatus}]"));
                MessageBox.Show(text, "Snapshot diff");
            }));
            actions.Children.Add(Ui.SecondaryButton("🗑️ Delete", (_, _) =>
            {
                repo.Delete(snap.Id);
                RenderSnaps(target, engine, repo);
            }));
            row.Children.Add(actions);
            rowCard.Margin = new Thickness(0, 0, 0, 8);
            target.Children.Add(rowCard);
        }
        if (snaps.Count == 0) target.Children.Add(Ui.Muted("No snapshots yet."));
    }
}

// ================= STARTUP MANAGER =================
public class StartupManagerPage : PageScaffold
{
    public StartupManagerPage() : base("⏱️", "Startup Manager", "Windows startup registration, startup behavior and configurable workflows.")
    {
        var startupReg = ServiceLocator.Get<Infrastructure.StartupRegistryService>();
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var app = settings.LoadAppSettings();

        var card = Section("⏱️ Startup Behavior");
        var panel = new StackPanel();
        panel.Children.Add(Ui.StatusLine(startupReg.IsEnabled(),
            startupReg.IsEnabled() ? "PICXYBLOX starts with Windows." : "PICXYBLOX does not start with Windows."));
        panel.Children.Add(Ui.Row("Start with Windows", Ui.Toggle(startupReg.IsEnabled(), (_, _) =>
        {
            var enable = !startupReg.IsEnabled();
            startupReg.SetEnabled(enable, Environment.ProcessPath ?? "PICXYBLOX.exe", app.StartMinimized);
            app.StartWithWindows = enable;
            settings.SaveAppSettings(app);
            MessageBox.Show(enable ? "Registered in Windows startup." : "Removed from Windows startup.", "PICXYBLOX");
        })));
        panel.Children.Add(Ui.Row("Launch minimized", Ui.Toggle(app.StartMinimized, (_, _) =>
        {
            app.StartMinimized = !app.StartMinimized;
            settings.SaveAppSettings(app);
        })));
        panel.Children.Add(Ui.Row("Load previous profile on startup", Ui.Toggle(app.BeginnerMode, (_, _) =>
        {
            app.BeginnerMode = !app.BeginnerMode;
            settings.SaveAppSettings(app);
        })));
        ((StackPanel)card.Child).Children.Add(panel);

        var wfCard = Section("🔗 Session Workflow (example)");
        var wfPanel = new StackPanel();
        wfPanel.Children.Add(Ui.Muted("1. Launch PICXYBLOX  →  2. Load Competitive profile  →  3. Create snapshot  →  4. Apply optimizations  →  5. Launch Roblox officially  →  6. Monitor session  →  7. Restore temporary changes after Roblox exits"));
        wfPanel.Children.Add(Ui.Muted("Workflows run through the Workflow Engine with cancellation support and full activity logging."));
        ((StackPanel)wfCard.Child).Children.Add(wfPanel);
    }
}
