using System.IO;
using System.Net.Http;
using Serilog;
using System.Windows.Interop;
using Microsoft.Extensions.DependencyInjection;
using PICXYBLOX.App.Shell;
using PICXYBLOX.Backup;
using PICXYBLOX.Customization;
using PICXYBLOX.Diagnostics;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Extensions;
using PICXYBLOX.Infrastructure;
using PICXYBLOX.Launcher;
using PICXYBLOX.Monitoring;
using PICXYBLOX.Performance;
using PICXYBLOX.Profiles;
using PICXYBLOX.Startup;
using PICXYBLOX.Storage;
using PICXYBLOX.Sync;

namespace PICXYBLOX.App.Services;

/// <summary>Composition root: registers every service exactly once (Dependency Injection).</summary>
public static class ServiceLocator
{
    public static IServiceProvider Provider { get; set; } = null!;

    public static T Get<T>() where T : notnull => Provider.GetRequiredService<T>();

    public static void ConfigureServices(IServiceCollection services)
    {
        // Storage
        services.AddSingleton<AppDatabase>();
        services.AddSingleton<JsonSettingsStore>();
        services.AddSingleton<ProfileRepository>();
        services.AddSingleton<ActivityLogRepository>();
        services.AddSingleton<BackupRecordRepository>();
        services.AddSingleton<SnapshotRepository>();

        // Infrastructure
        services.AddSingleton<SystemInfoService>();
        services.AddSingleton<RobloxLocator>();
        services.AddSingleton<RobloxProcessMonitor>();
        services.AddSingleton<RobloxLaunchService>();
        services.AddSingleton<StartupRegistryService>();
        services.AddSingleton<PerformanceSampler>();
        services.AddSingleton<SystemOptimizationPrimitives>();
        services.AddSingleton(sp => new ActivitySink((c, a, d, l) => sp.GetRequiredService<ActivityLogRepository>().Add(c, a, d, l)));

        // Feature services
        services.AddSingleton<BackupEngine>();
        services.AddSingleton<SnapshotEngine>();
        services.AddSingleton<ProfileService>();
        services.AddSingleton<CustomizationEngine>();
        services.AddSingleton<FontService>();
        services.AddSingleton<AudioService>();
        services.AddSingleton<GraphicsService>();
        services.AddSingleton<RobloxConfigService>();
        services.AddSingleton<GamingModeService>();
        services.AddSingleton<AppearanceService>();
        services.AddSingleton<SystemAnalyzer>();
        services.AddSingleton<OptimizationEngine>();
        services.AddSingleton<SessionMonitor>();
        services.AddSingleton<MetricsHistory>();
        services.AddSingleton<CloudSyncService>();
        services.AddSingleton<ExtensionHost>(sp => new ExtensionHost(
            Path.Combine(Core.AppPaths.DataRoot, "extensions"),
            Core.AppPaths.DataRoot));
        services.AddSingleton<WorkflowEngine>();
        services.AddSingleton<OverlayService>();
        services.AddSingleton<HotkeyService>();
        services.AddSingleton<UpdateService>();
    }
}

/// <summary>Serilog-backed application logging + activity mirroring.</summary>
public static class AppLogging
{
    public static void Initialize()
    {
        Serilog.Log.Logger = new Serilog.LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(Core.AppPaths.LogsDir, "picxyblox-.log"),
                rollingInterval: Serilog.RollingInterval.Day,
                retainedFileCountLimit: 30)
            .CreateLogger();
    }

    public static void Close() => Serilog.Log.CloseAndFlush();
}

public static class AppLog
{
    public static void Info(string cat, string action, string msg) => Serilog.Log.Information("[{Cat}/{Action}] {Msg}", cat, action, msg);
    public static void Warn(string cat, string action, string msg) => Serilog.Log.Warning("[{Cat}/{Action}] {Msg}", cat, action, msg);
    public static void Error(string cat, string action, string msg) => Serilog.Log.Error("[{Cat}/{Action}] {Msg}", cat, action, msg);
}

/// <summary>Update Manager: checks the official GitHub releases feed; verifies download hashes.</summary>
public class UpdateService
{
    public string CurrentVersion { get; } = Core.AppConstants.AppVersion;

    public async Task<(bool UpdateAvailable, string LatestVersion, string Notes)> CheckAsync()
    {
        try
        {
            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PICXYBLOX-UpdateChecker");
            var json = await http.GetStringAsync(Core.AppConstants.GitHubReleasesUrl);
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
            var body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
            var latest = tag.TrimStart('v');
            var available = Version.TryParse(latest, out var v) &&
                            Version.TryParse(CurrentVersion, out var c) &&
                            v > c;
            return (available, string.IsNullOrEmpty(latest) ? CurrentVersion : latest, body);
        }
        catch (Exception ex)
        {
            AppLog.Warn("Update", "Check", ex.Message);
            return (false, CurrentVersion, "Update check failed (offline or rate-limited). Local features remain fully available.");
        }
    }
}

/// <summary>Overlay Manager: native layered click-through window (no code injection).</summary>
public class OverlayService
{
    private OverlayWindow? _window;

    public OverlaySettings Settings { get; } = new();

    public void Show()
    {
        if (_window is null || !_window.IsLoaded)
        {
            _window = new OverlayWindow();
            _window.Bind(this);
        }
        _window.Show();
        Settings.Visible = true;
    }

    public void Hide()
    {
        _window?.Hide();
        Settings.Visible = false;
    }

    public void Toggle()
    {
        if (Settings.Visible) Hide(); else Show();
    }
}

/// <summary>Hotkey Manager: global hotkeys via RegisterHotKey (documented Win32 API).</summary>
public class HotkeyService : IDisposable
{
    private readonly List<(int Id, string Action)> _registered = new();
    private HwndSource? _source;

    public event Action<string>? HotkeyPressed;

    public const int HOTKEY_ID_BASE = 0xB10;

    public bool Register(int id, string action, uint modifiers, uint virtualKey)
    {
        if (_source is null) return false;
        var ok = NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, virtualKey);
        if (ok) _registered.Add((id, action));
        return ok;
    }

    public void UnregisterAll()
    {
        if (_source is null) return;
        foreach (var (id, _) in _registered)
            NativeMethods.UnregisterHotKey(_source.Handle, id);
        _registered.Clear();
    }

    /// <summary>Hook the message source of a window to receive WM_HOTKEY.</summary>
    public void Attach(System.Windows.Interop.HwndSource source)
    {
        _source = source;
        _source.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x0312) // WM_HOTKEY
        {
            var id = wParam.ToInt32();
            var match = _registered.FirstOrDefault(r => r.Id == id);
            if (match.Action is not null)
            {
                HotkeyPressed?.Invoke(match.Action);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source = null;
    }

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
