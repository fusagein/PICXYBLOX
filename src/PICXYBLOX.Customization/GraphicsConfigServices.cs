using System.IO;
using System.Diagnostics;
using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Infrastructure;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Customization;

/// <summary>Graphics Manager: resolution profiles through documented display APIs.</summary>
public class GraphicsService
{
    private readonly JsonSettingsStore _settings;
    private readonly ActivityLogRepository _log;

    public GraphicsService(JsonSettingsStore settings, ActivityLogRepository log)
    {
        _settings = settings;
        _log = log;
    }

    public List<DisplayInfo> GetDisplays() => DisplayInterop.CollectDisplays();

    public class ResolutionProfile
    {
        public string Name { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshRate { get; set; }
    }

    public List<ResolutionProfile> GetPresets()
    {
        var displays = GetDisplays();
        var current = displays.FirstOrDefault(d => d.IsPrimary) ?? displays.FirstOrDefault();
        var presets = new List<ResolutionProfile>();
        foreach (var (w, h) in new[] { (3840, 2160), (2560, 1440), (1920, 1080), (1600, 900), (1280, 720) })
        {
            presets.Add(new ResolutionProfile
            {
                Name = $"{w} x {h}",
                Width = w,
                Height = h,
                RefreshRate = current?.RefreshRateHz > 0 ? current.RefreshRateHz : 60
            });
        }
        return presets;
    }

    public Result ApplyResolution(ResolutionProfile profile)
    {
        var displays = GetDisplays();
        var target = displays.FirstOrDefault(d => d.IsPrimary) ?? displays.FirstOrDefault();
        if (target is null) return Result.Fail("No display detected.");

        var ok = DisplayInterop.ApplyDisplayMode(target.DeviceName, profile.Width, profile.Height, profile.RefreshRate);
        if (!ok) return Result.Fail("Windows rejected the display mode change (unsupported mode for this display).");

        var roblox = _settings.LoadRobloxSettings();
        roblox.DisplayWidth = profile.Width;
        roblox.DisplayHeight = profile.Height;
        roblox.DisplayRefreshRate = profile.RefreshRate;
        _settings.SaveRobloxSettings(roblox);
        _log.Add("Graphics", "ApplyResolution", $"{profile.Name} @{profile.RefreshRate}Hz applied.");
        return Result.Ok($"Display set to {profile.Name} @{profile.RefreshRate}Hz.");
    }

    public Result RestoreDefaults()
    {
        var roblox = _settings.LoadRobloxSettings();
        roblox.DisplayWidth = null;
        roblox.DisplayHeight = null;
        roblox.DisplayRefreshRate = null;
        _settings.SaveRobloxSettings(roblox);
        _log.Add("Graphics", "RestoreDefaults", "Graphics profile cleared; Windows defaults in effect.");
        return Result.Ok("Graphics profile cleared.");
    }
}

/// <summary>
/// Configuration Manager: validated editing of Roblox ClientAppSettings.json.
/// Only explicitly added keys are written; no invented keys, no blind edits.
/// </summary>
public class RobloxConfigService
{
    private readonly JsonSettingsStore _settings;
    private readonly ActivityLogRepository _log;

    public RobloxConfigService(JsonSettingsStore settings, ActivityLogRepository log)
    {
        _settings = settings;
        _log = log;
    }

    /// <summary>Finds the active Roblox version folder's ClientAppSettings.json (managed file).</summary>
    public string? FindClientAppSettingsPath()
    {
        var locator = new RobloxLocator();
        var install = locator.GetLatestInstallation();
        return install is null ? null : Path.Combine(install.InstallPath, "ClientAppSettings.json");
    }

    public Dictionary<string, string> GetManagedKeys() => _settings.LoadRobloxSettings().ClientAppSettings;

    public Result SetKey(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key)) return Result.Fail("Key is required.");
        if (key.Any(char.IsWhiteSpace)) return Result.Fail("Keys cannot contain whitespace.");
        var roblox = _settings.LoadRobloxSettings();
        roblox.ClientAppSettings[key.Trim()] = value.Trim();
        _settings.SaveRobloxSettings(roblox);
        _log.Add("Configuration", "SetKey", $"{key} = {value}");
        return Result.Ok($"Key '{key}' recorded.");
    }

    public Result RemoveKey(string key)
    {
        var roblox = _settings.LoadRobloxSettings();
        if (!roblox.ClientAppSettings.Remove(key))
            return Result.Fail($"Key '{key}' is not managed.");
        _settings.SaveRobloxSettings(roblox);
        _log.Add("Configuration", "RemoveKey", key);
        return Result.Ok($"Key '{key}' removed.");
    }

    /// <summary>Writes managed keys to ClientAppSettings.json after backing up the previous file.</summary>
    public Result ApplyToRoblox()
    {
        var path = FindClientAppSettingsPath();
        if (path is null) return Result.Fail("Roblox installation not detected — cannot apply configuration.");
        try
        {
            if (File.Exists(path))
            {
                var backup = path + $".bak_{DateTime.UtcNow:yyyyMMddHHmmss}";
                File.Copy(path, backup, overwrite: true);
            }
            var keys = GetManagedKeys();
            var json = System.Text.Json.JsonSerializer.Serialize(keys, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
            _log.Add("Configuration", "ApplyToRoblox", $"Wrote {keys.Count} key(s) to {path}");
            return Result.Ok($"Applied {keys.Count} managed key(s) to ClientAppSettings.json (previous file backed up).");
        }
        catch (Exception ex)
        {
            return Result.Fail($"Apply failed: {ex.Message}", ex);
        }
    }
}

/// <summary>Gaming Mode: composes reversible optimizations around a Roblox session.</summary>
public class GamingModeService
{
    private readonly JsonSettingsStore _settings;
    private readonly SystemOptimizationPrimitives _primitives;
    private readonly ActivityLogRepository _log;

    public GamingModeService(JsonSettingsStore settings, SystemOptimizationPrimitives primitives, ActivityLogRepository log)
    {
        _settings = settings;
        _primitives = primitives;
        _log = log;
    }

    public bool IsActive => _settings.LoadRobloxSettings().GamingModeEnabled;

    public Result Enable()
    {
        var roblox = _settings.LoadRobloxSettings();
        roblox.GamingModeEnabled = true;
        roblox.PowerPlanPreference = "HighPerformance";
        _settings.SaveRobloxSettings(roblox);
        var ok = _primitives.SetPowerPlan(SystemOptimizationPrimitives.HighPerformanceGuid);
        _log.Add("GamingMode", "Enable", ok ? "Gaming Mode enabled (high performance power plan)." : "Gaming Mode enabled; power plan change failed.");
        return ok
            ? Result.Ok("Gaming Mode enabled.")
            : Result.Ok("Gaming Mode enabled. Power plan could not be changed (needs permission or unsupported plan).");
    }

    public Result Disable()
    {
        var roblox = _settings.LoadRobloxSettings();
        roblox.GamingModeEnabled = false;
        roblox.PowerPlanPreference = "Balanced";
        _settings.SaveRobloxSettings(roblox);
        _primitives.SetPowerPlan(SystemOptimizationPrimitives.BalancedGuid);
        _log.Add("GamingMode", "Disable", "Gaming Mode disabled; balanced power plan restored.");
        return Result.Ok("Gaming Mode disabled; balanced power plan restored.");
    }
}
