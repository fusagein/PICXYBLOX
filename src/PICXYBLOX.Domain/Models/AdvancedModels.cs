using PICXYBLOX.Domain.Enums;

namespace PICXYBLOX.Domain.Models;

/// <summary>Cloud sync is optional and provider-abstracted. Local-first always works offline.</summary>
public interface ICloudSyncProvider
{
    string ProviderName { get; }
    bool IsAvailable { get; }
    Task<bool> UploadAsync(string localPath, string remoteKey, CancellationToken ct = default);
    Task<bool> DownloadAsync(string remoteKey, string localPath, CancellationToken ct = default);
    Task<IReadOnlyList<string>> ListAsync(string prefix, CancellationToken ct = default);
}

public class SyncRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ProviderName { get; set; } = string.Empty;
    public string ItemKind { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public SyncStatus Status { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Detail { get; set; } = string.Empty;
}

public class ExtensionManifest
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public string Author { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string EntryAssembly { get; set; } = string.Empty;
    public string EntryType { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
    public string MinimumAppVersion { get; set; } = "1.0.0";
}

public class ExtensionRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ExtensionManifest Manifest { get; set; } = new();
    public string InstallPath { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public bool LoadFailed { get; set; }
    public string LastError { get; set; } = string.Empty;
}

public class StartupWorkflow
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Workflow";
    public bool Enabled { get; set; }
    public List<WorkflowStep> Steps { get; set; } = new();
}

public class WorkflowStep
{
    public WorkflowStepType Type { get; set; }
    public string Argument { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
}

public class HotkeyBinding
{
    public string ActionId { get; set; } = string.Empty;
    public string ActionLabel { get; set; } = string.Empty;
    public string Gesture { get; set; } = string.Empty;
    public bool Enabled { get; set; }
}

public class OverlaySettings
{
    public bool Visible { get; set; }
    public bool ShowCpu { get; set; } = true;
    public bool ShowRam { get; set; } = true;
    public bool ShowFps { get; set; } = true;
    public bool ShowSessionTimer { get; set; }
    public double Opacity { get; set; } = 0.85;
    public string Position { get; set; } = "TopRight";
}
