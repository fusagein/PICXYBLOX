using System.IO;
using System.Text.Json;
using PICXYBLOX.Core.Results;

namespace PICXYBLOX.Customization;

/// <summary>Appearance Manager: local outfit collections, tags and quick access to official Roblox tools.</summary>
public class AppearanceService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public class Outfit
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = "Outfit";
        public List<string> Tags { get; set; } = new();
        public List<string> ItemLinks { get; set; } = new();
        public string Notes { get; set; } = string.Empty;
        public DateTimeOffset SavedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    private readonly string _storePath;
    public List<Outfit> Outfits { get; private set; } = new();

    public AppearanceService(string? dataDirectory = null)
    {
        var dir = dataDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PICXYBLOX");
        Directory.CreateDirectory(dir);
        _storePath = Path.Combine(dir, "outfits.json");
        Load();
    }

    public Result SaveOutfit(Outfit outfit)
    {
        if (string.IsNullOrWhiteSpace(outfit.Name)) return Result.Fail("Outfit name is required.");
        var existing = Outfits.FirstOrDefault(o => o.Id == outfit.Id);
        if (existing is not null) Outfits.Remove(existing);
        outfit.SavedAt = DateTimeOffset.UtcNow;
        Outfits.Add(outfit);
        Persist();
        return Result.Ok($"Outfit '{outfit.Name}' saved.");
    }

    public Result DeleteOutfit(Guid id)
    {
        var removed = Outfits.RemoveAll(o => o.Id == id);
        if (removed == 0) return Result.Fail("Outfit not found.");
        Persist();
        return Result.Ok("Outfit deleted.");
    }

    /// <summary>Opens the official Roblox avatar editor (no account automation).</summary>
    public void OpenRobloxAvatarEditor()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = Core.AppConstants.RobloxAvatarUrl,
                UseShellExecute = true
            });
        }
        catch { /* caller reports */ }
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_storePath))
                Outfits = JsonSerializer.Deserialize<List<Outfit>>(File.ReadAllText(_storePath), JsonOptions) ?? new();
        }
        catch { Outfits = new(); }
    }

    private void Persist() => File.WriteAllText(_storePath, JsonSerializer.Serialize(Outfits, JsonOptions));
}
