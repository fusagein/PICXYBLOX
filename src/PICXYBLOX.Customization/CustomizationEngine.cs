using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Customization;

/// <summary>
/// Roblox Customization Engine: centralized registry of independently configurable modules.
/// Every module carries a truthful compatibility classification and is never faked.
/// </summary>
public class CustomizationEngine
{
    private readonly JsonSettingsStore _settings;
    private readonly ActivityLogRepository _log;

    public CustomizationEngine(JsonSettingsStore settings, ActivityLogRepository log)
    {
        _settings = settings;
        _log = log;
    }

    /// <summary>Builds the module catalog with current, DETECTED states.</summary>
    public List<CustomizationModule> GetModules()
    {
        var roblox = _settings.LoadRobloxSettings();
        return new List<CustomizationModule>
        {
            new()
            {
                Id = "graphics", Title = "Graphics Manager",
                Description = "Resolution profiles, refresh rate and display preferences.",
                Compatibility = CompatibilityLevel.Supported,
                Enabled = roblox.DisplayWidth is not null,
                CurrentState = roblox.DisplayWidth is { } w ? $"{w}x{roblox.DisplayHeight} @{roblox.DisplayRefreshRate}Hz" : "Using system defaults",
                StateDetail = "Applied through documented Windows display APIs."
            },
            new()
            {
                Id = "fonts", Title = "Font Manager",
                Description = "Font discovery, preview, collections and profiles.",
                Compatibility = CompatibilityLevel.Conditional,
                Enabled = roblox.FavoriteFonts.Count > 0,
                CurrentState = roblox.FavoriteFonts.Count > 0 ? $"{roblox.FavoriteFonts.Count} favorite font(s)" : "No font profile active",
                StateDetail = "Roblox does not expose a supported interface-font replacement API. Windows font management is supported; Roblox-internal font replacement is classified UNSUPPORTED and is not performed."
            },
            new()
            {
                Id = "ui", Title = "UI Customization",
                Description = "Supported UI scaling and accessibility preferences.",
                Compatibility = CompatibilityLevel.Conditional,
                Enabled = roblox.UiScalingOverride,
                CurrentState = roblox.UiScalingOverride ? $"Scale {roblox.UiScale}x" : "Default scaling",
                StateDetail = "UI scaling affects the Windows environment in which Roblox runs; in-experience UI code injection is never performed."
            },
            new()
            {
                Id = "audio", Title = "Audio Manager",
                Description = "Playback device selection, volume profiles and app volume.",
                Compatibility = CompatibilityLevel.Supported,
                Enabled = roblox.AudioProfileId is not null,
                CurrentState = roblox.AudioProfileId is not null ? "Audio profile active" : "Using Windows defaults",
                StateDetail = "Managed through documented Windows audio APIs."
            },
            new()
            {
                Id = "appearance", Title = "Appearance Manager",
                Description = "Avatar shortcuts, saved outfits and item collections.",
                Compatibility = CompatibilityLevel.Supported,
                Enabled = true,
                CurrentState = "Collections available",
                StateDetail = "Outfit data is stored locally; Roblox avatar editing happens through official Roblox tools."
            },
            new()
            {
                Id = "clientflags", Title = "Configuration Manager",
                Description = "Verified Roblox ClientAppSettings.json management with backup/rollback.",
                Compatibility = CompatibilityLevel.Conditional,
                Enabled = roblox.ClientAppSettings.Count > 0,
                CurrentState = roblox.ClientAppSettings.Count > 0 ? $"{roblox.ClientAppSettings.Count} managed key(s)" : "No managed keys",
                StateDetail = "Only keys you explicitly add are written; undocumented flags are never treated as guaranteed functionality."
            }
        };
    }

    public Result ResetModule(string moduleId)
    {
        var roblox = _settings.LoadRobloxSettings();
        switch (moduleId)
        {
            case "graphics":
                roblox.DisplayWidth = null; roblox.DisplayHeight = null; roblox.DisplayRefreshRate = null;
                break;
            case "ui":
                roblox.UiScalingOverride = false; roblox.UiScale = 1.0;
                break;
            case "clientflags":
                roblox.ClientAppSettings.Clear();
                break;
            case "fonts":
                roblox.FavoriteFonts.Clear();
                break;
            default:
                return Result.Fail($"Unknown module '{moduleId}'.");
        }
        _settings.SaveRobloxSettings(roblox);
        _log.Add("Customization", "ResetModule", $"Module '{moduleId}' reset to defaults.");
        return Result.Ok($"Module '{moduleId}' reset to defaults.");
    }
}
