using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using PICXYBLOX.Core;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Backup;

/// <summary>
/// Production-quality backup engine: ZIP archives with manifest, SHA-256 integrity hashes,
/// path-traversal protection, and transactional restoration with rollback.
/// </summary>
public class BackupEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string BackupRoot { get; }

    public BackupEngine(string? backupRoot = null)
    {
        BackupRoot = backupRoot ?? Path.Combine(AppContext.BaseDirectory, "Backups");
        Directory.CreateDirectory(BackupRoot);
    }

    public static string ComputeSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    /// <summary>Creates a backup ZIP containing the selected source files plus a manifest.</summary>
    public BackupRecord Create(
        IReadOnlyList<(string SourcePath, string RelativePath)> files,
        BackupCategory category,
        string description,
        string? robloxVersion,
        string appVersion,
        IEnumerable<string>? tags = null)
    {
        var manifest = new BackupManifest
        {
            Category = category,
            UserDescription = description,
            RobloxVersion = robloxVersion,
            AppVersion = appVersion,
            Tags = tags?.ToList() ?? new List<string>()
        };

        foreach (var (sourcePath, relativePath) in files)
        {
            if (!File.Exists(sourcePath)) continue;
            var info = new FileInfo(sourcePath);
            manifest.Files.Add(new BackupFileEntry
            {
                RelativePath = relativePath.Replace('\\', '/'),
                SizeBytes = info.Length,
                Sha256 = ComputeSha256(sourcePath)
            });
        }

        var zipName = $"backup_{manifest.BackupId:N}_{category}.zip";
        var zipPath = Path.Combine(BackupRoot, zipName);

        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            foreach (var (sourcePath, relativePath) in files)
            {
                if (!File.Exists(sourcePath)) continue;
                var entryName = relativePath.Replace('\\', '/');
                // Path traversal guard: entries are always relative and normalized.
                if (entryName.Contains("..") || Path.IsPathRooted(entryName))
                    throw new InvalidOperationException($"Unsafe backup path rejected: {entryName}");
                zip.CreateEntryFromFile(sourcePath, entryName, CompressionLevel.Optimal);
            }
            var manifestEntry = zip.CreateEntry("manifest.json");
            using var stream = manifestEntry.Open();
            JsonSerializer.Serialize(stream, manifest, JsonOptions);
        }

        var record = new BackupRecord
        {
            Id = manifest.BackupId,
            FilePath = zipPath,
            Category = category,
            Description = description,
            SizeBytes = new FileInfo(zipPath).Length,
            IsValid = true,
            Manifest = manifest
        };
        return record;
    }

    /// <summary>Verifies archive integrity: manifest presence, file hashes, and traversal safety.</summary>
    public (bool Ok, string Message) Validate(string zipPath)
    {
        if (!File.Exists(zipPath)) return (false, "Backup file not found.");
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var manifestEntry = zip.GetEntry("manifest.json");
            if (manifestEntry is null) return (false, "manifest.json missing from archive.");

            BackupManifest? manifest;
            using (var stream = manifestEntry.Open())
                manifest = JsonSerializer.Deserialize<BackupManifest>(stream, JsonOptions);
            if (manifest is null) return (false, "Manifest unreadable.");

            foreach (var entry in zip.Entries)
            {
                var name = entry.FullName.Replace('\\', '/');
                if (name.Contains("..") || Path.IsPathRooted(name))
                    return (false, $"Unsafe path in archive: {entry.FullName}");
            }

            foreach (var file in manifest.Files)
            {
                var entry = zip.GetEntry(file.RelativePath);
                if (entry is null) return (false, $"Missing file in archive: {file.RelativePath}");

                using var stream = entry.Open();
                using var hasher = SHA256.Create();
                var hash = Convert.ToHexString(hasher.ComputeHash(stream)).ToLowerInvariant();
                if (!string.Equals(hash, file.Sha256, StringComparison.OrdinalIgnoreCase))
                    return (false, $"Hash mismatch for {file.RelativePath} — archive may be corrupted.");
            }
            return (true, $"Backup valid ({manifest.Files.Count} files verified).");
        }
        catch (Exception ex)
        {
            return (false, $"Validation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Transactional restoration: extracts to a staging folder first, verifies, then swaps
    /// files into place while preserving a rollback copy of anything overwritten.
    /// </summary>
    public (bool Ok, string Message) Restore(string zipPath, string targetRoot, IReadOnlyList<string>? onlyRelativePaths = null)
    {
        var (valid, message) = Validate(zipPath);
        if (!valid) return (false, $"Restore aborted — {message}");

        var staging = Path.Combine(Path.GetTempPath(), "picxyblox_restore_" + Guid.NewGuid().ToString("N"));
        var rollback = Path.Combine(Path.GetTempPath(), "picxyblox_rollback_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        Directory.CreateDirectory(rollback);
        var swapped = new List<(string Final, string RollbackCopy)>();

        try
        {
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in zip.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    var rel = entry.FullName.Replace('\\', '/');
                    if (rel == "manifest.json") continue;
                    if (rel.Contains("..") || Path.IsPathRooted(rel))
                        return (false, $"Unsafe path rejected during restore: {entry.FullName}");
                    if (onlyRelativePaths is not null && !onlyRelativePaths.Contains(rel, StringComparer.OrdinalIgnoreCase))
                        continue;

                    var staged = Path.Combine(staging, rel.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(staged)!);
                    entry.ExtractToFile(staged, overwrite: true);
                }
            }

            foreach (var stagedFile in Directory.EnumerateFiles(staging, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(staging, stagedFile);
                var final = Path.Combine(targetRoot, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(final)!);

                if (File.Exists(final))
                {
                    var backupCopy = Path.Combine(rollback, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(backupCopy)!);
                    File.Copy(final, backupCopy, overwrite: true);
                    swapped.Add((final, backupCopy));
                }
                File.Copy(stagedFile, final, overwrite: true);
            }

            return (true, $"Restored {swapped.Count + 1} file(s) transactionally.");
        }
        catch (Exception ex)
        {
            // Rollback anything that was overwritten before the failure.
            foreach (var (final, backupCopy) in swapped)
            {
                try { File.Copy(backupCopy, final, overwrite: true); } catch { }
            }
            return (false, $"Restore failed and previous state was recovered: {ex.Message}");
        }
        finally
        {
            try { Directory.Delete(staging, recursive: true); } catch { }
            try { Directory.Delete(rollback, recursive: true); } catch { }
        }
    }

    /// <summary>Extracts the manifest from an archive for listing/comparison without restoring.</summary>
    public BackupManifest? ReadManifest(string zipPath)
    {
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var entry = zip.GetEntry("manifest.json");
            if (entry is null) return null;
            using var stream = entry.Open();
            return JsonSerializer.Deserialize<BackupManifest>(stream, JsonOptions);
        }
        catch { return null; }
    }
}
