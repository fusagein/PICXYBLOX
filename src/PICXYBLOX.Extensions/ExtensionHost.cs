using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Extensions;

/// <summary>Contract every extension must implement. Host never elevates extension code.</summary>
public interface IPicxyExtension
{
    string Name { get; }
    void Initialize(IExtensionHostContext context);
    void Shutdown();
}

public interface IExtensionHostContext
{
    void Log(string message);
    string DataDirectory { get; }
}

/// <summary>
/// Extension discovery, validation, loading and permission display.
/// Security: explicit permissions, manifest validation, safe-mode boot, no arbitrary elevation.
/// </summary>
public class ExtensionHost : IExtensionHostContext
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public string ExtensionsDirectory { get; }
    public string DataDirectory { get; }
    public bool SafeMode { get; set; }
    public List<ExtensionRecord> Records { get; } = new();
    public List<string> HostLog { get; } = new();

    private readonly List<(ExtensionRecord Record, IPicxyExtension Instance, AssemblyLoadContext Context)> _loaded = new();

    public ExtensionHost(string extensionsDirectory, string dataDirectory)
    {
        ExtensionsDirectory = extensionsDirectory;
        DataDirectory = dataDirectory;
        Directory.CreateDirectory(extensionsDirectory);
        Directory.CreateDirectory(dataDirectory);
    }

    public void Log(string message) => HostLog.Add($"[{DateTime.Now:HH:mm:ss}] {message}");

    /// <summary>Scans extension folders for manifest.json + entry assembly. Never executes during scan.</summary>
    public List<ExtensionRecord> Discover()
    {
        Records.Clear();
        foreach (var dir in Directory.EnumerateDirectories(ExtensionsDirectory))
        {
            var manifestPath = Path.Combine(dir, "manifest.json");
            if (!File.Exists(manifestPath)) continue;
            try
            {
                var manifest = JsonSerializer.Deserialize<ExtensionManifest>(File.ReadAllText(manifestPath), JsonOptions);
                if (manifest is null || string.IsNullOrWhiteSpace(manifest.Id)) continue;
                Records.Add(new ExtensionRecord
                {
                    Manifest = manifest,
                    InstallPath = dir,
                    Enabled = false
                });
            }
            catch (Exception ex)
            {
                Records.Add(new ExtensionRecord
                {
                    Manifest = new ExtensionManifest { Id = Path.GetFileName(dir), Name = Path.GetFileName(dir) },
                    InstallPath = dir,
                    LoadFailed = true,
                    LastError = $"Invalid manifest: {ex.Message}"
                });
            }
        }
        return Records;
    }

    public Result Enable(Guid recordId)
    {
        if (SafeMode) return Result.Fail("Safe Mode is active — third-party extensions are not loaded.");
        var rec = Records.FirstOrDefault(r => r.Id == recordId);
        if (rec is null) return Result.Fail("Extension not found.");
        if (rec.LoadFailed) return Result.Fail($"Extension has a load error: {rec.LastError}");

        try
        {
            var assemblyPath = Path.Combine(rec.InstallPath, rec.Manifest.EntryAssembly);
            if (!File.Exists(assemblyPath)) return Result.Fail("Entry assembly missing from the extension folder.");

            var context = new AssemblyLoadContext($"ext_{rec.Manifest.Id}", isCollectible: true);
            var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(assemblyPath));
            var type = assembly.GetType(rec.Manifest.EntryType, throwOnError: false);
            if (type is null || !typeof(IPicxyExtension).IsAssignableFrom(type))
                return Result.Fail("Entry type does not implement IPicxyExtension.");

            var instance = (IPicxyExtension)Activator.CreateInstance(type)!;
            instance.Initialize(this);
            _loaded.Add((rec, instance, context));
            rec.Enabled = true;
            rec.LoadFailed = false;
            rec.LastError = string.Empty;
            Log($"Extension '{rec.Manifest.Name}' v{rec.Manifest.Version} enabled. Permissions: {string.Join(", ", rec.Manifest.Permissions)}");
            return Result.Ok($"Extension '{rec.Manifest.Name}' enabled.");
        }
        catch (Exception ex)
        {
            rec.LoadFailed = true;
            rec.LastError = ex.Message;
            Log($"Failed to enable '{rec.Manifest.Name}': {ex.Message}");
            return Result.Fail($"Load failed: {ex.Message}", ex);
        }
    }

    public Result Disable(Guid recordId)
    {
        var entry = _loaded.FirstOrDefault(e => e.Record.Id == recordId);
        if (entry.Instance is null) return Result.Fail("Extension is not loaded.");
        try { entry.Instance.Shutdown(); } catch { /* shutdown errors are non-fatal */ }
        entry.Context.Unload();
        _loaded.Remove(entry);
        entry.Record.Enabled = false;
        Log($"Extension '{entry.Record.Manifest.Name}' disabled.");
        return Result.Ok($"Extension '{entry.Record.Manifest.Name}' disabled.");
    }
}
