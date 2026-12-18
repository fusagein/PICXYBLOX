using System.IO;
using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Sync;

/// <summary>
/// Optional cloud synchronization with a provider abstraction — no hardcoded cloud vendor.
/// Local-first: everything works fully offline; sync is additive.
/// </summary>
public class FolderSyncProvider : ICloudSyncProvider
{
    private readonly string _root;
    public string ProviderName => "Folder";
    public bool IsAvailable => Directory.Exists(_root);

    public FolderSyncProvider(string root) => _root = root;

    public Task<bool> UploadAsync(string localPath, string remoteKey, CancellationToken ct = default)
    {
        try
        {
            var dest = Path.Combine(_root, remoteKey.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(localPath, dest, overwrite: true);
            return Task.FromResult(true);
        }
        catch { return Task.FromResult(false); }
    }

    public Task<bool> DownloadAsync(string remoteKey, string localPath, CancellationToken ct = default)
    {
        try
        {
            var src = Path.Combine(_root, remoteKey.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(src)) return Task.FromResult(false);
            Directory.CreateDirectory(Path.GetDirectoryName(localPath)!);
            File.Copy(src, localPath, overwrite: true);
            return Task.FromResult(true);
        }
        catch { return Task.FromResult(false); }
    }

    public Task<IReadOnlyList<string>> ListAsync(string prefix, CancellationToken ct = default)
    {
        try
        {
            if (!Directory.Exists(_root)) return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            var files = Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(_root, f).Replace('\\', '/'))
                .Where(f => f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return Task.FromResult<IReadOnlyList<string>>(files);
        }
        catch { return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>()); }
    }
}

public class CloudSyncService
{
    private readonly ActivityLogRepository _log;
    public ICloudSyncProvider? Provider { get; private set; }

    public CloudSyncService(ActivityLogRepository log) => _log = log;

    public void ConfigureProvider(ICloudSyncProvider provider) => Provider = provider;

    public async Task<Result> SyncFileAsync(string localPath, string remoteKey, CancellationToken ct = default)
    {
        if (Provider is null) return Result.Fail("No sync provider configured. Local functionality remains fully available offline.");
        if (!Provider.IsAvailable) return Result.Fail($"Provider '{Provider.ProviderName}' is not available.");

        var ok = await Provider.UploadAsync(localPath, remoteKey, ct);
        var status = ok ? SyncStatus.Synced : SyncStatus.Failed;
        _log.Add("CloudSync", "SyncFile", $"{remoteKey}: {status}", ok ? Domain.Enums.LogLevel.Info : Domain.Enums.LogLevel.Warning);
        return ok
            ? Result.Ok($"Synced '{remoteKey}' via {Provider.ProviderName}.")
            : Result.Fail($"Sync failed for '{remoteKey}'.");
    }

    /// <summary>Detects conflicts by comparing sizes/hashes of local vs remote copies.</summary>
    public async Task<Result<List<string>>> DetectConflictsAsync(string localDir, string prefix, CancellationToken ct = default)
    {
        if (Provider is null || !Provider.IsAvailable)
            return Result.Fail<List<string>>("Sync provider unavailable.");
        var conflicts = new List<string>();
        var remote = await Provider.ListAsync(prefix, ct);
        foreach (var key in remote)
        {
            var local = Path.Combine(localDir, key.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(local)) { conflicts.Add($"{key}: missing locally"); continue; }
            var tmp = Path.GetTempFileName();
            if (await Provider.DownloadAsync(key, tmp, ct))
            {
                if (!string.Equals(Backup.BackupEngine.ComputeSha256(local), Backup.BackupEngine.ComputeSha256(tmp), StringComparison.OrdinalIgnoreCase))
                    conflicts.Add($"{key}: content differs");
            }
            try { File.Delete(tmp); } catch { }
        }
        return Result.Ok(conflicts);
    }
}
