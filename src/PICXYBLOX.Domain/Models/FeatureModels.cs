using PICXYBLOX.Domain.Enums;

namespace PICXYBLOX.Domain.Models;

public class FontInfo
{
    public string FamilyName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public FontSource Source { get; set; }
    public bool IsFavorite { get; set; }
}

public class FontCollection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Collection";
    public List<string> FontFamilies { get; set; } = new();
}

/// <summary>Documents the actual Roblox font customization support status — never faked.</summary>
public class RobloxFontSupportStatus
{
    public CompatibilityLevel RobloxFontReplacement { get; set; } = CompatibilityLevel.Unsupported;
    public string Explanation { get; set; } =
        "The Roblox client does not expose an officially supported interface for replacing its interface typography. " +
        "Internal asset replacement is unsupported and is not performed by PICXYBLOX. " +
        "Font Manager therefore manages the Windows font library, previews, and font profiles for use in supported contexts.";
    public bool WindowsFontManagementAvailable { get; set; } = true;
    public bool PicxyAppFontsAvailable { get; set; } = true;
}

public class AudioDeviceInfo
{
    public string Id { get; set; } = string.Empty;
    public string FriendlyName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; }
}

public class AudioProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Audio Profile";
    public string DeviceId { get; set; } = string.Empty;
    public float MasterVolume { get; set; }
    public float RobloxAppVolume { get; set; } = 1.0f;
}

public class OptimizationOperation
{
    public string Id { get; set; } = string.Empty;
    public OptimizationCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string PossibleBenefit { get; set; } = string.Empty;
    public string Risk { get; set; } = string.Empty;
    public bool IsSelected { get; set; } = true;
    public bool IsReversible { get; set; } = true;
}

public class OptimizationPlan
{
    public OptimizationPresetKind Preset { get; set; }
    public List<OptimizationOperation> Operations { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class OptimizationRecord
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Preset { get; set; } = string.Empty;
    public string OperationId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Details { get; set; } = string.Empty;
    public bool RolledBack { get; set; }
}

public class DiagnosticReport
{
    public SystemSnapshot System { get; set; } = new();
    public RobloxInstallation? Roblox { get; set; }
    public List<string> Bottlenecks { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public DateTimeOffset GeneratedAt { get; set; } = DateTimeOffset.UtcNow;
}
