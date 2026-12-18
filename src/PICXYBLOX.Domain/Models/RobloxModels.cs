namespace PICXYBLOX.Domain.Models;

public class RobloxInstallation
{
    public string InstallPath { get; set; } = string.Empty;
    public string VersionFolderName { get; set; } = string.Empty;
    public string? VersionString { get; set; }
    public DateTimeOffset? DetectedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool PlayerExists { get; set; }
    public string PlayerExePath { get; set; } = string.Empty;
}

public class RobloxProcessState
{
    public bool IsRunning { get; set; }
    public int ProcessId { get; set; }
    public double CpuPercent { get; set; }
    public long MemoryBytes { get; set; }
    public TimeSpan Uptime { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
}

public class SessionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedAt { get; set; }
    public TimeSpan Duration => (EndedAt ?? DateTimeOffset.UtcNow) - StartedAt;
    public string? RobloxVersion { get; set; }
    public string? ProfileName { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class LaunchHistoryEntry
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string? RobloxVersion { get; set; }
    public string? ProfileUsed { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
