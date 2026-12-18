using System.IO;
using System.Text.Json;
using PICXYBLOX.Core;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Storage;

/// <summary>
/// Centralized JSON configuration management. App settings and Roblox settings are
/// stored in INDEPENDENT files with independent lifecycles.
/// </summary>
public class JsonSettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _appSettingsPath;
    private readonly string _robloxSettingsPath;

    public JsonSettingsStore(string? dataDirectory = null)
    {
        var dir = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppConstants.DataFolderName);
        Directory.CreateDirectory(dir);
        _appSettingsPath = Path.Combine(dir, "app-settings.json");
        _robloxSettingsPath = Path.Combine(dir, "roblox-settings.json");
    }

    public string AppSettingsPath => _appSettingsPath;
    public string RobloxSettingsPath => _robloxSettingsPath;

    public AppSettings LoadAppSettings() => LoadOrDefault<AppSettings>(_appSettingsPath) ?? new AppSettings();
    public RobloxSettings LoadRobloxSettings() => LoadOrDefault<RobloxSettings>(_robloxSettingsPath) ?? new RobloxSettings();

    public void SaveAppSettings(AppSettings settings) => Save(_appSettingsPath, settings);
    public void SaveRobloxSettings(RobloxSettings settings) => Save(_robloxSettingsPath, settings);

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);

    /// <summary>Validation of imported configuration — rejects invalid JSON and empty payloads.</summary>
    public static bool TryValidateJson<T>(string json, out T? value, out string error)
    {
        value = default;
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(json)) { error = "Configuration is empty."; return false; }
        try
        {
            value = JsonSerializer.Deserialize<T>(json, Options);
            if (value is null) { error = "Configuration deserialized to null."; return false; }
            return true;
        }
        catch (Exception ex)
        {
            error = $"Invalid configuration: {ex.Message}";
            return false;
        }
    }

    private static T? LoadOrDefault<T>(string path) where T : class
    {
        try
        {
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
        }
        catch
        {
            return null;
        }
    }

    private static void Save<T>(string path, T value)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Options));
        File.Move(tmp, path, overwrite: true);
    }
}
