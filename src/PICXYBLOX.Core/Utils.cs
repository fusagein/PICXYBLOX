using System.Security.Cryptography;
using System.Text;

namespace PICXYBLOX.Core;

/// <summary>Central data paths with optional Portable Mode (isolated data directory).</summary>
public static class AppPaths
{
    public static bool PortableMode { get; } =
        File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.txt")) ||
        Environment.GetCommandLineArgs().Any(a => a.Equals("--portable", StringComparison.OrdinalIgnoreCase));

    public static string DataRoot { get; } = PortableMode
        ? Path.Combine(AppContext.BaseDirectory, "Data")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppConstants.DataFolderName);

    public static string AppEngineRoot => Path.Combine(DataRoot, "app-engine");
    public static string RobloxEngineRoot => Path.Combine(DataRoot, "roblox-engine");
    public static string ProfilesDir => Path.Combine(DataRoot, "profiles");
    public static string BackupsDir => Path.Combine(DataRoot, "backups");
    public static string SnapshotsDir => Path.Combine(DataRoot, "snapshots");
    public static string LogsDir => Path.Combine(DataRoot, "logs");
    public static string ExtensionsDir => Path.Combine(DataRoot, "extensions");
    public static string DatabaseFile => Path.Combine(DataRoot, "picxyblox.db");

    public static void EnsureCreated()
    {
        foreach (var d in new[] { DataRoot, AppEngineRoot, RobloxEngineRoot, ProfilesDir, BackupsDir, SnapshotsDir, LogsDir, ExtensionsDir })
            Directory.CreateDirectory(d);
    }
}

/// <summary>SHA-256 helpers for backup integrity.</summary>
public static class HashUtil
{
    public static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static string Sha256Text(string text)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
