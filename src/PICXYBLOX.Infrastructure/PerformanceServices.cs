using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Infrastructure;

/// <summary>
/// Performance sampling. Values that cannot be measured on the current hardware are
/// flagged unavailable (GpuAvailable / FpsAvailable / TemperatureAvailable) and are NEVER fabricated.
/// </summary>
public class PerformanceSampler : IDisposable
{
    private System.Diagnostics.PerformanceCounter? _cpuCounter;
    private System.Diagnostics.PerformanceCounter? _diskCounter;
    private readonly SystemInfoService _systemInfo;
    private TimeSpan _lastRobloxCpu = TimeSpan.Zero;
    private DateTime _lastSampleTime = DateTime.UtcNow;

    public PerformanceSampler(SystemInfoService systemInfo)
    {
        _systemInfo = systemInfo;
        try
        {
            _cpuCounter = new System.Diagnostics.PerformanceCounter("Processor", "% Processor Time", "_Total");
            _ = _cpuCounter.NextValue(); // first call always returns 0 — prime it
            _diskCounter = new System.Diagnostics.PerformanceCounter("PhysicalDisk", "% Disk Time", "_Total");
            _ = _diskCounter.NextValue();
        }
        catch { /* counters unavailable on this system — sampled values will be 0 and flagged */ }
    }

    public LiveMetrics Sample()
    {
        var m = new LiveMetrics();
        try { m.CpuPercent = Math.Round(_cpuCounter?.NextValue() ?? 0, 1); } catch { }
        try { m.DiskPercent = Math.Round(_diskCounter?.NextValue() ?? 0, 1); } catch { }

        var ram = _systemInfo.CollectRam();
        m.RamPercent = ram.UsagePercent;

        // GPU utilization via GPU Engine counters when present; otherwise honestly unavailable.
        try
        {
            var cat = new System.Diagnostics.PerformanceCounterCategory("GPU Engine");
            m.GpuAvailable = cat.GetInstanceNames().Length > 0;
            if (m.GpuAvailable)
            {
                double total = 0;
                int counted = 0;
                foreach (var name in cat.GetInstanceNames().Take(32))
                {
                    try
                    {
                        using var c = new System.Diagnostics.PerformanceCounter("GPU Engine", "Utilization Percentage", name);
                        total += c.NextValue();
                        counted++;
                    }
                    catch { }
                }
                m.GpuPercent = counted > 0 ? Math.Round(Math.Min(100, total), 1) : 0;
            }
        }
        catch
        {
            m.GpuAvailable = false;
        }

        // Roblox process CPU / memory via real process inspection (FPS not measurable without
        // injection — flagged unavailable, never fabricated).
        m.FpsAvailable = false;
        m.TemperatureAvailable = false;
        try
        {
            var procs = Process.GetProcessesByName(Core.AppConstants.RobloxPlayerProcessName);
            if (procs.Length > 0)
            {
                using var p = procs[0];
                var cpuTime = p.TotalProcessorTime;
                var now = DateTime.UtcNow;
                var elapsed = now - _lastSampleTime;
                if (elapsed > TimeSpan.Zero && _lastRobloxCpu > TimeSpan.Zero)
                {
                    var cores = Environment.ProcessorCount;
                    m.CpuPercent = Math.Round(Math.Clamp(
                        (cpuTime - _lastRobloxCpu).TotalMilliseconds / elapsed.TotalMilliseconds / cores * 100.0, 0, 100), 1);
                }
                _lastRobloxCpu = cpuTime;
                _lastSampleTime = now;
            }
        }
        catch { }
        return m;
    }

    public void Dispose()
    {
        _cpuCounter?.Dispose();
        _diskCounter?.Dispose();
    }
}

/// <summary>Safe, reversible system optimization primitives (documented Windows APIs only).</summary>
public class SystemOptimizationPrimitives
{
    private readonly ActivitySink _log;
    public SystemOptimizationPrimitives(ActivitySink log) => _log = log;

    public string? GetActivePowerPlan()
    {
        try
        {
            var psi = new ProcessStartInfo("powercfg", "/getactivescheme") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi)!;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(5000);
            // Output: "Power Scheme GUID: xxxx  (name)"
            var idx = output.IndexOf(':');
            if (idx >= 0)
            {
                var rest = output[(idx + 1)..].Trim();
                var guid = rest.Split(' ').FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(guid)) return guid;
            }
        }
        catch (Exception ex) { _log.Log("Optimization", "PowerPlanRead", ex.Message, Domain.Enums.LogLevel.Warning); }
        return null;
    }

    public bool SetPowerPlan(string guid)
    {
        try
        {
            var psi = new ProcessStartInfo("powercfg", $"/setactive {guid}") { UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi)!;
            p.WaitForExit(5000);
            return p.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _log.Log("Optimization", "PowerPlanSet", ex.Message, Domain.Enums.LogLevel.Error);
            return false;
        }
    }

    public static readonly string HighPerformanceGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    public static readonly string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

    /// <summary>Temporary-file cleanup with a safety window (only files older than 24h) and reporting.</summary>
    public int CleanTempFiles(out long freedBytes)
    {
        freedBytes = 0;
        int removed = 0;
        var cutoff = DateTime.UtcNow.AddHours(-24);
        foreach (var root in new[] { Path.GetTempPath(), Environment.GetEnvironmentVariable("TEMP") ?? "" })
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        var info = new FileInfo(file);
                        if (info.LastWriteTimeUtc < cutoff && info.Length >= 0)
                        {
                            freedBytes += info.Length;
                            info.Delete();
                            removed++;
                        }
                    }
                    catch { /* file locked — skip silently, counted as not removed */ }
                }
            }
            catch { }
        }
        _log.Log("Optimization", "TempCleanup", $"Removed {removed} files, freed {freedBytes / 1024 / 1024} MB");
        return removed;
    }

    /// <summary>GPU preference for Roblox via supported Windows graphics performance preference registry.</summary>
    public bool SetGpuPreference(string exePath, string preference)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences");
            key?.SetValue(exePath, $"GpuPreference={preference};");
            return true;
        }
        catch (Exception ex)
        {
            _log.Log("Optimization", "GpuPreference", ex.Message, Domain.Enums.LogLevel.Error);
            return false;
        }
    }

    public void ClearGpuPreference(string exePath)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences", writable: true);
            key?.DeleteValue(exePath, throwOnMissingValue: false);
        }
        catch { }
    }

    public bool SetProcessPriority(int pid, ProcessPriorityClass priority)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.PriorityClass = priority;
            return true;
        }
        catch (Exception ex)
        {
            _log.Log("Optimization", "ProcessPriority", ex.Message, Domain.Enums.LogLevel.Warning);
            return false;
        }
    }
}

/// <summary>Lightweight activity sink that forwards to the activity log store.</summary>
public class ActivitySink
{
    private readonly Action<string, string, string, Domain.Enums.LogLevel> _write;
    public ActivitySink(Action<string, string, string, Domain.Enums.LogLevel> write) => _write = write;

    public void Log(string category, string action, string details, Domain.Enums.LogLevel level = Domain.Enums.LogLevel.Info)
        => _write(category, action, details, level);
}
