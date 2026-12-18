using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
using PICXYBLOX.Core;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Infrastructure;

/// <summary>Roblox installation detection and official launch mechanisms. No auth bypass.</summary>
public class RobloxLocator
{
    /// <summary>Detects supported installation locations (LocalAppData Roblox\Versions).</summary>
    public List<RobloxInstallation> DetectInstallations()
    {
        var results = new List<RobloxInstallation>();
        var versionsRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Roblox", "Versions");
        if (!Directory.Exists(versionsRoot)) return results;

        foreach (var dir in Directory.EnumerateDirectories(versionsRoot))
        {
            var playerExe = Path.Combine(dir, "RobloxPlayerBeta.exe");
            if (!File.Exists(playerExe)) continue;
            var version = Path.GetFileName(dir);
            if (version.StartsWith("version-", StringComparison.OrdinalIgnoreCase))
                version = version["version-".Length..];
            results.Add(new RobloxInstallation
            {
                InstallPath = dir,
                VersionFolderName = Path.GetFileName(dir),
                VersionString = version,
                PlayerExists = true,
                PlayerExePath = playerExe,
                DetectedAt = DateTimeOffset.UtcNow
            });
        }
        return results;
    }

    public RobloxInstallation? GetLatestInstallation()
        => DetectInstallations().OrderByDescending(i => i.DetectedAt ?? DateTimeOffset.MinValue).FirstOrDefault();
}

public class RobloxProcessMonitor
{
    public RobloxProcessState GetState()
    {
        var state = new RobloxProcessState();
        var procs = Process.GetProcessesByName(AppConstants.RobloxPlayerProcessName);
        try
        {
            if (procs.Length == 0) return state;
            var p = procs[0];
            state.IsRunning = true;
            state.ProcessId = p.Id;
            state.StartedAt = p.StartTime;
            state.Uptime = DateTime.Now - p.StartTime;
            state.MemoryBytes = p.WorkingSet64;
        }
        catch { /* process may have exited during inspection — reported as-is */ }
        finally
        {
            foreach (var p in procs) p.Dispose();
        }
        return state;
    }

    public bool IsRunning => Process.GetProcessesByName(AppConstants.RobloxPlayerProcessName).Length > 0;
}

public class RobloxLaunchService
{
    private readonly RobloxLocator _locator;
    private readonly RobloxProcessMonitor _monitor;

    public RobloxLaunchService(RobloxLocator locator, RobloxProcessMonitor monitor)
    {
        _locator = locator;
        _monitor = monitor;
    }

    /// <summary>Launches via the official roblox-player: protocol (supported official mechanism).</summary>
    public bool LaunchOfficial(string? extraProtocol = null)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = string.IsNullOrWhiteSpace(extraProtocol) ? AppConstants.RobloxPlayerProtocol : extraProtocol,
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch
        {
            // Fallback: launch the detected player executable directly.
            var install = _locator.GetLatestInstallation();
            if (install is null || !install.PlayerExists) return false;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = install.PlayerExePath, UseShellExecute = true });
                return true;
            }
            catch { return false; }
        }
    }

    public void OpenRobloxWebsite()
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = "https://www.roblox.com/", UseShellExecute = true });
        }
        catch { /* browser launch failed — caller reports */ }
    }

    public RobloxProcessState MonitorState() => _monitor.GetState();
}

/// <summary>Startup (Run key) management via supported registry API.</summary>
public class StartupRegistryService
{
    private const string AppRunValue = "PICXYBLOX";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(AppConstants.RunKeyPath, writable: false);
        return key?.GetValue(AppRunValue) is not null;
    }

    public void SetEnabled(bool enabled, string exePath, bool minimized)
    {
        using var key = Registry.CurrentUser.OpenSubKey(AppConstants.RunKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(AppConstants.RunKeyPath);
        if (enabled)
        {
            var args = minimized ? " --minimized" : "";
            key.SetValue(AppRunValue, $"\"{exePath}\"{args}");
        }
        else
        {
            key.DeleteValue(AppRunValue, throwOnMissingValue: false);
        }
    }
}
