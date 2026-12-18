using PICXYBLOX.Domain.Enums;

namespace PICXYBLOX.Domain.Models;

/// <summary>Settings that affect ONLY the PICXYBLOX application. Independent from Roblox settings.</summary>
public class AppSettings
{
    public string Theme { get; set; } = "Dark";
    public string AccentColor { get; set; } = "#A78BFA";
    public bool CompactUi { get; set; }
    public double UiDensity { get; set; } = 1.0;
    public bool AnimationsEnabled { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; }
    public bool MinimizeToTray { get; set; }
    public bool CloseToTray { get; set; }
    public string Language { get; set; } = "en-US";
    public bool BeginnerMode { get; set; } = true;
    public List<string> DashboardWidgets { get; set; } = new() { "RobloxStatus", "SystemMetrics", "ActiveProfile", "RecentActivity", "QuickActions" };
    public bool LaunchPreBackup { get; set; } = true;
    public bool LaunchPreOptimize { get; set; }
    public bool PostSessionRestore { get; set; } = true;
}

/// <summary>Settings that affect the ROBLOX experience. Independent from app settings.</summary>
public class RobloxSettings
{
    public string ActiveExperienceProfile { get; set; } = "General";
    public string ActiveCustomizationProfile { get; set; } = "Default";
    public bool GamingModeEnabled { get; set; }
    public string PowerPlanPreference { get; set; } = "Balanced";
    public string? GpuPreference { get; set; }
    public string? AudioProfileId { get; set; }
    public int? DisplayWidth { get; set; }
    public int? DisplayHeight { get; set; }
    public int? DisplayRefreshRate { get; set; }
    public bool UiScalingOverride { get; set; }
    public double UiScale { get; set; } = 1.0;
    public bool HighContrastHint { get; set; }
    public Dictionary<string, string> ClientAppSettings { get; set; } = new();
    public List<string> FavoriteFonts { get; set; } = new();
}

/// <summary>A single customization module of the Roblox Customization Engine.</summary>
public class CustomizationModule
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CompatibilityLevel Compatibility { get; set; }
    public bool Enabled { get; set; }
    public string CurrentState { get; set; } = "Unknown";
    public string StateDetail { get; set; } = string.Empty;
}

public class AppInfo
{
    public string Name { get; set; } = "PICXYBLOX";
    public string Version { get; set; } = "1.0.0";
    public string DataDirectory { get; set; } = string.Empty;
    public bool PortableMode { get; set; }
}
