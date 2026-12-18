using System.IO;
using System.Windows;
using System.Windows.Controls;
using PICXYBLOX.App.Services;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.UI.Controls;

namespace PICXYBLOX.App.Pages;

// ================= OVERLAY MANAGER =================
public class OverlayManagerPage : PageScaffold
{
    public OverlayManagerPage() : base("🖼️", "Overlay Manager", "Native performance overlay — CPU, RAM, FPS status and session timer. No code injection into Roblox.")
    {
        var overlay = ServiceLocator.Get<OverlayService>();
        var s = overlay.Settings;

        var card = Section("🖼️ Overlay Settings");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Row("Show overlay", Ui.Toggle(s.Visible, (_, _) =>
        {
            if (s.Visible) overlay.Hide(); else overlay.Show();
        })));
        panel.Children.Add(Ui.Row("Show CPU", Ui.Toggle(s.ShowCpu, (_, _) => s.ShowCpu = !s.ShowCpu)));
        panel.Children.Add(Ui.Row("Show RAM", Ui.Toggle(s.ShowRam, (_, _) => s.ShowRam = !s.ShowRam)));
        panel.Children.Add(Ui.Row("Show FPS status", Ui.Toggle(s.ShowFps, (_, _) => s.ShowFps = !s.ShowFps)));
        panel.Children.Add(Ui.Row("Show session timer", Ui.Toggle(s.ShowSessionTimer, (_, _) => s.ShowSessionTimer = !s.ShowSessionTimer)));

        var opacity = new Slider { Minimum = 0.3, Maximum = 1.0, Value = s.Opacity, Width = 260, VerticalAlignment = VerticalAlignment.Center };
        var opacityLabel = Ui.Muted($"Opacity: {Math.Round(s.Opacity * 100)}%");
        opacity.ValueChanged += (_, e) =>
        {
            s.Opacity = Math.Round(e.NewValue, 2);
            opacityLabel.Text = $"Opacity: {Math.Round(s.Opacity * 100)}%";
        };
        panel.Children.Add(Ui.Row("Opacity", opacity));
        panel.Children.Add(opacityLabel);
        ((StackPanel)card.Child).Children.Add(panel);

        var posCard = Section("📍 Position");
        var posPanel = new StackPanel();
        posPanel.Children.Add(Ui.Muted("Position presets adjust the overlay window on the desktop work area."));
        var positions = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var pos in new[] { "TopRight", "TopLeft", "BottomRight", "BottomLeft" })
        {
            positions.Children.Add(Ui.SecondaryButton(pos, (_, _) =>
            {
                s.Position = pos;
                MessageBox.Show($"Overlay position set to {pos}. Re-open the overlay to apply.", "PICXYBLOX");
            }));
        }
        posPanel.Children.Add(positions);
        ((StackPanel)posCard.Child).Children.Add(posPanel);
    }
}

// ================= HOTKEY MANAGER =================
public class HotkeyManagerPage : PageScaffold
{
    public HotkeyManagerPage() : base("⌨️", "Hotkey Manager", "Global hotkeys through the documented RegisterHotKey API. No process interference.")
    {
        var hotkeys = ServiceLocator.Get<HotkeyService>();

        var card = Section("⌨️ Global Hotkeys");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted("Hotkeys work while PICXYBLOX is running. Gestures are configurable below."));

        var bindings = new[]
        {
            new Domain.Models.HotkeyBinding { ActionId = "ToggleOverlay", ActionLabel = "Toggle performance overlay", Gesture = "Ctrl+Shift+O", Enabled = true },
            new Domain.Models.HotkeyBinding { ActionId = "QuickProfile", ActionLabel = "Quick profile switching", Gesture = "Ctrl+Shift+P", Enabled = true },
            new Domain.Models.HotkeyBinding { ActionId = "LaunchRoblox", ActionLabel = "Launch Roblox", Gesture = "Ctrl+Shift+L", Enabled = true },
            new Domain.Models.HotkeyBinding { ActionId = "CreateBackup", ActionLabel = "Create quick backup", Gesture = "Ctrl+Shift+B", Enabled = true },
        };

        foreach (var b in bindings)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
            row.Children.Add(Ui.Muted($"{b.ActionLabel}"));
            row.Children.Add(new TextBlock
            {
                Text = $"   {b.Gesture}",
                FontFamily = Ui.Font,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = Ui.Brush("#A78BFA"),
                VerticalAlignment = VerticalAlignment.Center
            });
            row.Children.Add(Ui.SecondaryButton("Change", (_, _) => MessageBox.Show("Enter a new gesture in the next dialog version — gesture capture runs through the HotkeyService.", "PICXYBLOX")));
            panel.Children.Add(row);
        }
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= EXTENSION MANAGER =================
public class ExtensionManagerPage : PageScaffold
{
    public ExtensionManagerPage() : base("🧩", "Extension Manager", "Extension discovery, permissions, enable/disable and safe mode. No arbitrary elevated execution.")
    {
        var host = ServiceLocator.Get<Extensions.ExtensionHost>();

        var safetyCard = Section("🛡️ Security");
        var safetyPanel = new StackPanel();
        safetyPanel.Children.Add(Ui.Muted("• Extensions declare explicit permissions in manifest.json."));
        safetyPanel.Children.Add(Ui.Muted("• Packages are validated before loading (manifest + entry type check)."));
        safetyPanel.Children.Add(Ui.Muted("• The host never elevates extension code or executes arbitrary commands."));
        safetyPanel.Children.Add(Ui.Row("Safe Mode (disable all third-party extensions)", Ui.Toggle(host.SafeMode, (_, _) =>
        {
            host.SafeMode = !host.SafeMode;
            if (host.SafeMode)
                foreach (var rec in host.Records.Where(r => r.Enabled).ToList())
                    host.Disable(rec.Id);
        })));
        ((StackPanel)safetyCard.Child).Children.Add(safetyPanel);

        var listCard = Section("📦 Installed Extensions");
        var listPanel = new StackPanel();
        var list = new StackPanel();
        listPanel.Children.Add(Ui.PrimaryButton("🔄 Scan extensions folder", (_, _) =>
        {
            host.Discover();
            Render(list, host);
        }));
        listPanel.Children.Add(list);
        Render(list, host);
        ((StackPanel)listCard.Child).Children.Add(listPanel);
    }

    private static void Render(StackPanel target, Extensions.ExtensionHost host)
    {
        target.Children.Clear();
        foreach (var rec in host.Records)
        {
            var rowCard = Ui.InnerCard(new StackPanel());
            var row = (StackPanel)rowCard.Child!;
            row.Children.Add(new TextBlock
            {
                Text = $"{rec.Manifest.Name} v{rec.Manifest.Version}  ·  by {rec.Manifest.Author}",
                FontFamily = Ui.Font,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = Ui.Brush("#F4F4F0")
            });
            row.Children.Add(Ui.Muted(rec.Manifest.Description));
            row.Children.Add(Ui.Muted($"Permissions: {(rec.Manifest.Permissions.Count == 0 ? "none" : string.Join(", ", rec.Manifest.Permissions))}"));
            if (rec.LoadFailed) row.Children.Add(Ui.Muted($"⚠️ Load error: {rec.LastError}"));
            var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            actions.Children.Add(Ui.PrimaryButton(rec.Enabled ? "Disable" : "Enable", (_, _) =>
            {
                if (rec.Enabled) host.Disable(rec.Id);
                else
                {
                    var r = host.Enable(rec.Id);
                    MessageBox.Show(r.Message, "PICXYBLOX");
                }
                Render(target, host);
            }));
            row.Children.Add(actions);
            rowCard.Margin = new Thickness(0, 0, 0, 8);
            target.Children.Add(rowCard);
        }
        if (host.Records.Count == 0) target.Children.Add(Ui.Muted("No extensions discovered. Drop extension folders into the extensions directory."));
    }
}

// ================= CLOUD SYNC =================
public class CloudSyncPage : PageScaffold
{
    public CloudSyncPage() : base("☁️", "Cloud Sync", "Optional synchronization with a provider abstraction — no hardcoded cloud vendor. Local-first, works offline.")
    {
        var sync = ServiceLocator.Get<Sync.CloudSyncService>();
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();

        var localCard = Section("💻 Local-first");
        var localPanel = new StackPanel();
        localPanel.Children.Add(Ui.StatusLine(true, "All PICXYBLOX features work fully without an internet connection."));
        localPanel.Children.Add(Ui.Muted("Cloud sync is additive: profiles, configurations and backups can be synchronized when a provider is configured."));
        ((StackPanel)localCard.Child).Children.Add(localPanel);

        var provCard = Section("🔌 Provider");
        var provPanel = new StackPanel();
        provPanel.Children.Add(Ui.CompatChip("CONDITIONAL"));
        provPanel.Children.Add(Ui.Muted("Provider abstraction is ready (ICloudSyncProvider). Configure a sync folder (e.g. a Dropbox/OneDrive local folder) to enable synchronization."));

        var folderInput = Ui.Input("Sync folder path");
        provPanel.Children.Add(folderInput);
        provPanel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) });
        provPanel.Children.Add(Ui.PrimaryButton("Use folder as sync target", (_, _) =>
        {
            var path = folderInput.Text.Trim();
            if (!Directory.Exists(path))
            {
                MessageBox.Show("Folder does not exist.", "PICXYBLOX");
                return;
            }
            sync.ConfigureProvider(new Sync.FolderSyncProvider(path));
            MessageBox.Show("Folder sync provider configured.", "PICXYBLOX");
        }));
        ((StackPanel)provCard.Child).Children.Add(provPanel);

        var selCard = Section("🎯 Selective Synchronization");
        var selPanel = new StackPanel();
        selPanel.Children.Add(Ui.Row("Sync profiles", Ui.Toggle(true, (_, _) => { })));
        selPanel.Children.Add(Ui.Row("Sync configurations", Ui.Toggle(true, (_, _) => { })));
        selPanel.Children.Add(Ui.Row("Sync backups", Ui.Toggle(false, (_, _) => { })));
        selPanel.Children.Add(Ui.Muted("Conflicts are detected by content hash and reported — both copies are kept."));
        ((StackPanel)selCard.Child).Children.Add(selPanel);
    }
}

// ================= ACTIVITY LOGS =================
public class ActivityLogsPage : PageScaffold
{
    public ActivityLogsPage() : base("📊", "Activity & Log Center", "Searchable operation history with filtering, date ranges and exportable reports.")
    {
        var repo = ServiceLocator.Get<Storage.ActivityLogRepository>();

        var filterCard = Section("🔎 Filter");
        var filterPanel = new StackPanel();
        var catInput = Ui.Input("Category (empty = all)");
        var list = new StackPanel();
        filterPanel.Children.Add(catInput);
        var buttons = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(Ui.PrimaryButton("Apply filter", (_, _) => Render(list, repo, catInput.Text.Trim())));
        buttons.Children.Add(Ui.SecondaryButton("Export report", (_, _) =>
        {
            var entries = repo.Query(limit: 2000);
            var text = string.Join("\n", entries.Select(e => $"{e.Timestamp:o} [{e.Level}] {e.Category}/{e.Action}: {e.Details}"));
            var path = Path.Combine(Core.AppPaths.DataRoot, $"activity_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            File.WriteAllText(path, text);
            MessageBox.Show($"Exported {entries.Count} entries to:\n{path}", "PICXYBLOX");
        }));
        filterPanel.Children.Add(buttons);
        ((StackPanel)filterCard.Child).Children.Add(filterPanel);

        var listCard = Section("📋 Entries");
        var listPanel = new StackPanel();
        listPanel.Children.Add(list);
        Render(list, repo, "");
        ((StackPanel)listCard.Child).Children.Add(listPanel);
    }

    private static void Render(StackPanel target, Storage.ActivityLogRepository repo, string category)
    {
        target.Children.Clear();
        var entries = repo.Query(string.IsNullOrWhiteSpace(category) ? null : category, limit: 200);
        foreach (var e in entries)
        {
            var color = e.Level switch
            {
                LogLevel.Error => "#E5484D",
                LogLevel.Warning => "#F5A623",
                _ => "#9A9A94"
            };
            target.Children.Add(new TextBlock
            {
                Text = $"{e.Timestamp.ToLocalTime():g}  [{e.Category}] {e.Action} — {e.Details}",
                FontFamily = Ui.Font,
                FontSize = 11,
                Foreground = Ui.Brush(color),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 2)
            });
        }
        if (entries.Count == 0) target.Children.Add(Ui.Muted("No log entries match."));
    }
}

// ================= APP APPEARANCE =================
public class AppAppearancePage : PageScaffold
{
    public AppAppearancePage() : base("🎨", "Application Appearance", "Theme and density settings that affect ONLY PICXYBLOX — never mixed with Roblox customization profiles.")
    {
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var app = settings.LoadAppSettings();

        var scopeCard = Section("◆ Scope");
        var scopePanel = new StackPanel();
        scopePanel.Children.Add(Ui.Muted("◆ [PICXYBLOX] These preferences change the PICXYBLOX interface only."));
        scopePanel.Children.Add(Ui.Muted("Roblox appearance is managed separately in ROBLOX CUSTOMIZATION → Appearance Manager."));
        ((StackPanel)scopeCard.Child).Children.Add(scopePanel);

        var themeCard = Section("🌗 Theme");
        var themePanel = new StackPanel();
        themePanel.Children.Add(Ui.Row("Dark theme (default)", Ui.Toggle(app.Theme == "Dark", (_, _) =>
        {
            app.Theme = app.Theme == "Dark" ? "Light" : "Dark";
            settings.SaveAppSettings(app);
            MessageBox.Show("Theme preference saved. Dark is the default theme.", "PICXYBLOX");
        })));
        themePanel.Children.Add(Ui.Row("Compact UI", Ui.Toggle(app.CompactUi, (_, _) =>
        {
            app.CompactUi = !app.CompactUi;
            settings.SaveAppSettings(app);
        })));
        var density = new Slider { Minimum = 0.8, Maximum = 1.4, Value = app.UiDensity, Width = 240, VerticalAlignment = VerticalAlignment.Center };
        var densityLabel = Ui.Muted($"UI density: {app.UiDensity:0.0}x");
        density.ValueChanged += (_, e) =>
        {
            app.UiDensity = Math.Round(e.NewValue, 1);
            densityLabel.Text = $"UI density: {app.UiDensity:0.0}x";
            settings.SaveAppSettings(app);
        };
        themePanel.Children.Add(Ui.Row("UI density", density));
        themePanel.Children.Add(densityLabel);
        ((StackPanel)themeCard.Child).Children.Add(themePanel);

        var accentCard = Section("💜 Accent Color");
        var accentPanel = new StackPanel();
        accentPanel.Children.Add(Ui.Muted("Purple #A78BFA is the official accent. It is used selectively: primary actions, active navigation, selected controls, focus, progress bars and highlights."));
        var swatches = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (name, hex) in new[] { ("Purple", "#A78BFA"), ("Soft Violet", "#8B7FD4"), ("Muted Lilac", "#9B8AE0") })
        {
            var btn = Ui.SecondaryButton(name, (_, _) =>
            {
                app.AccentColor = hex;
                settings.SaveAppSettings(app);
                MessageBox.Show($"Accent set to {name} ({hex}).", "PICXYBLOX");
            });
            swatches.Children.Add(btn);
        }
        accentPanel.Children.Add(swatches);
        ((StackPanel)accentCard.Child).Children.Add(accentPanel);

        var animCard = Section("✨ Animations");
        var animPanel = new StackPanel();
        animPanel.Children.Add(Ui.Row("Enable animations", Ui.Toggle(app.AnimationsEnabled, (_, _) =>
        {
            app.AnimationsEnabled = !app.AnimationsEnabled;
            settings.SaveAppSettings(app);
        })));
        animPanel.Children.Add(Ui.Muted("Disabling animations removes non-essential transitions for maximum performance."));
        ((StackPanel)animCard.Child).Children.Add(animPanel);
    }
}

// ================= GENERAL SETTINGS =================
public class GeneralSettingsPage : PageScaffold
{
    public GeneralSettingsPage() : base("⚙️", "General Settings", "Behavior, notifications and operating mode.")
    {
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var app = settings.LoadAppSettings();

        var behaviorCard = Section("⚙️ Behavior");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Row("Notifications", Ui.Toggle(app.NotificationsEnabled, (_, _) =>
        {
            app.NotificationsEnabled = !app.NotificationsEnabled;
            settings.SaveAppSettings(app);
        })));
        panel.Children.Add(Ui.Row("Minimize to tray", Ui.Toggle(app.MinimizeToTray, (_, _) =>
        {
            app.MinimizeToTray = !app.MinimizeToTray;
            settings.SaveAppSettings(app);
        })));
        panel.Children.Add(Ui.Row("Close to tray", Ui.Toggle(app.CloseToTray, (_, _) =>
        {
            app.CloseToTray = !app.CloseToTray;
            settings.SaveAppSettings(app);
        })));
        ((StackPanel)behaviorCard.Child).Children.Add(panel);

        var modeCard = Section("🎚️ Operating Mode");
        var modePanel = new StackPanel();
        modePanel.Children.Add(Ui.Row("Beginner Mode", Ui.Toggle(app.BeginnerMode, (_, _) =>
        {
            app.BeginnerMode = !app.BeginnerMode;
            settings.SaveAppSettings(app);
        })));
        modePanel.Children.Add(Ui.Muted("Beginner Mode: simplified settings, guided optimization, presets and clear explanations."));
        modePanel.Children.Add(Ui.Muted("Advanced Mode: detailed configuration, snapshot comparison and fine-grained optimization controls."));
        ((StackPanel)modeCard.Child).Children.Add(modePanel);

        var langCard = Section("🌍 Language");
        var langPanel = new StackPanel();
        langPanel.Children.Add(Ui.Muted($"Current: {app.Language} (English). Additional language packs load through the extension system."));
        ((StackPanel)langCard.Child).Children.Add(langPanel);
    }
}

// ================= STORAGE MANAGEMENT =================
public class StorageManagementPage : PageScaffold
{
    public StorageManagementPage() : base("🗄️", "Storage Management", "Data directory overview, sizes and portable mode status.")
    {
        var settings = ServiceLocator.Get<Storage.JsonSettingsStore>();
        var db = ServiceLocator.Get<Storage.AppDatabase>();

        var card = Section("🗄️ Data Directory");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted($"Location: {Core.AppPaths.DataRoot}"));
        panel.Children.Add(Ui.Muted($"Database: {db.DatabasePath}"));
        panel.Children.Add(Ui.Muted($"App settings: {settings.AppSettingsPath}"));
        panel.Children.Add(Ui.Muted($"Roblox settings: {settings.RobloxSettingsPath}"));
        panel.Children.Add(Ui.StatusLine(!Core.AppPaths.PortableMode, Core.AppPaths.PortableMode
            ? "Portable Mode: active (data stored next to the executable)."
            : "Portable Mode: off (data stored in %LOCALAPPDATA%\\PICXYBLOX)."));

        var size = 0L;
        if (Directory.Exists(Core.AppPaths.DataRoot))
            size = Directory.EnumerateFiles(Core.AppPaths.DataRoot, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        panel.Children.Add(Ui.Muted($"Total data size: {size / 1024.0 / 1024:0.00} MB"));

        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(Ui.SecondaryButton("📂 Open data folder", (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = Core.AppPaths.DataRoot, UseShellExecute = true }); } catch { }
        }));
        ((StackPanel)card.Child).Children.Add(panel);

        var secretsCard = Section("🔐 Secrets");
        var secretsPanel = new StackPanel();
        secretsPanel.Children.Add(Ui.Muted("Roblox account credentials are NEVER stored. Any local secrets use Windows DPAPI / Credential Manager."));
        ((StackPanel)secretsCard.Child).Children.Add(secretsPanel);
    }
}

// ================= UPDATE MANAGER =================
public class UpdateManagerPage : PageScaffold
{
    public UpdateManagerPage() : base("🔄", "Update Manager", "Checks the official GitHub releases feed. Roblox itself always updates through its official mechanism.")
    {
        var updater = ServiceLocator.Get<UpdateService>();
        var card = Section("🔄 Updates");
        var panel = new StackPanel();
        var status = Ui.Muted($"Current version: {updater.CurrentVersion}");
        panel.Children.Add(status);
        var result = Ui.Muted("Press 'Check for updates' to query the official releases feed.");
        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 10) });
        panel.Children.Add(Ui.PrimaryButton("🔄 Check for updates", async (_, _) =>
        {
            result.Text = "Checking…";
            var (available, latest, notes) = await updater.CheckAsync();
            result.Text = available
                ? $"Update available: v{latest}\n{notes}"
                : $"Up to date (latest known: v{latest}). {notes}";
        }));
        panel.Children.Add(result);
        panel.Children.Add(Ui.Muted("Unverified update packages are never executed silently."));
        ((StackPanel)card.Child).Children.Add(panel);
    }
}

// ================= ABOUT =================
public class AboutPage : PageScaffold
{
    public AboutPage() : base("◆", "About PICXYBLOX", "Roblox Client Customization, Optimization & Management Suite.")
    {
        var card = Section("◆ PICXYBLOX");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Muted($"Version {Core.AppConstants.AppVersion}"));
        panel.Children.Add(Ui.Muted("Native Windows desktop application · C# · .NET 10 · WPF · SQLite"));
        panel.Children.Add(Ui.Muted("PICXYBLOX customizes and manages your Roblox experience through supported Windows and official Roblox mechanisms."));
        panel.Children.Add(Ui.Muted("It never injects code, modifies process memory, bypasses anti-cheat or automates Roblox accounts."));
        panel.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) });
        panel.Children.Add(Ui.SecondaryButton("🌐 GitHub Repository", (_, _) =>
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = "https://github.com/fusagein/PICXYBLOX", UseShellExecute = true }); } catch { }
        }));
        ((StackPanel)card.Child).Children.Add(panel);
    }
}
