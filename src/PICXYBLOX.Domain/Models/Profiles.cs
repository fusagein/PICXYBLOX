using PICXYBLOX.Domain.Enums;

namespace PICXYBLOX.Domain.Models;

public class Profile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Profile";
    public ProfileKind Kind { get; set; } = ProfileKind.Experience;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsBuiltIn { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>JSON-serialized settings payload owned by the profile.</summary>
    public string SettingsJson { get; set; } = "{}";
    public Dictionary<string, string> Tags { get; set; } = new();
}

public class BackupManifest
{
    public Guid BackupId { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string AppVersion { get; set; } = string.Empty;
    public string? RobloxVersion { get; set; }
    public BackupCategory Category { get; set; } = BackupCategory.Manual;
    public string UserDescription { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public List<BackupFileEntry> Files { get; set; } = new();
    public Dictionary<string, string> ConfigurationMetadata { get; set; } = new();
}

public class BackupFileEntry
{
    public string RelativePath { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
}

public class BackupRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FilePath { get; set; } = string.Empty;
    public BackupCategory Category { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public long SizeBytes { get; set; }
    public bool IsValid { get; set; } = true;
    public BackupManifest? Manifest { get; set; }
}

public class Snapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Snapshot";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string SourceModule { get; set; } = string.Empty;
    /// <summary>Key = config path, Value = serialized value.</summary>
    public Dictionary<string, string> Values { get; set; } = new();
}

public class SnapshotChange
{
    public string Key { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string SourceModule { get; set; } = string.Empty;
    public string OperationStatus { get; set; } = "Changed";
}

public class ActivityLogEntry
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Category { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public LogLevel Level { get; set; } = LogLevel.Info;
}
