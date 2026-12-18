using PICXYBLOX.Core.Results;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Storage;

namespace PICXYBLOX.Profiles;

/// <summary>Profile lifecycle: create, duplicate, rename, delete, import, export, activate, compare.</summary>
public class ProfileService
{
    private readonly ProfileRepository _repo;

    public ProfileService(ProfileRepository repo) => _repo = repo;

    public IReadOnlyList<Profile> GetAll() => _repo.GetAll();
    public Profile? Get(Guid id) => _repo.Get(id);
    public Profile? GetActive(ProfileKind kind) => _repo.GetAll().FirstOrDefault(p => p.Kind == kind && p.IsActive);

    public void EnsureBuiltInProfiles()
    {
        if (_repo.GetAll().Any(p => p.IsBuiltIn)) return;
        var builtIns = new (string Name, ProfileKind Kind, string Desc)[]
        {
            ("Competitive", ProfileKind.Experience, "Maximum responsiveness for competitive play."),
            ("Performance", ProfileKind.Experience, "Maximum FPS and minimal overhead."),
            ("Visual Quality", ProfileKind.Experience, "Best possible visuals."),
            ("Low-End System", ProfileKind.Experience, "Lightweight settings for modest hardware."),
            ("General", ProfileKind.Experience, "Balanced everyday defaults."),
        };
        foreach (var (name, kind, desc) in builtIns)
        {
            _repo.Upsert(new Profile
            {
                Name = name,
                Kind = kind,
                Description = desc,
                IsBuiltIn = true,
                SettingsJson = "{}"
            });
        }
    }

    public Result<Profile> Create(string name, ProfileKind kind, string description, string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(name)) return Result.Fail<Profile>("Profile name is required.");
        if (!JsonSettingsStore.TryValidateJson<object>(settingsJson, out _, out var err))
            return Result.Fail<Profile>(err);

        var profile = new Profile
        {
            Name = name.Trim(),
            Kind = kind,
            Description = description,
            SettingsJson = settingsJson
        };
        _repo.Upsert(profile);
        return Result.Ok(profile, $"Profile '{profile.Name}' created.");
    }

    public Result<Profile> Duplicate(Guid id)
    {
        var source = _repo.Get(id);
        if (source is null) return Result.Fail<Profile>("Profile not found.");
        var copy = new Profile
        {
            Name = source.Name + " (Copy)",
            Kind = source.Kind,
            Description = source.Description,
            SettingsJson = source.SettingsJson,
            Tags = new Dictionary<string, string>(source.Tags)
        };
        _repo.Upsert(copy);
        return Result.Ok(copy, "Profile duplicated.");
    }

    public Result Rename(Guid id, string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) return Result.Fail("New name is required.");
        var p = _repo.Get(id);
        if (p is null) return Result.Fail("Profile not found.");
        if (p.IsBuiltIn) return Result.Fail("Built-in profiles cannot be renamed.");
        p.Name = newName.Trim();
        p.UpdatedAt = DateTimeOffset.UtcNow;
        _repo.Upsert(p);
        return Result.Ok("Profile renamed.");
    }

    public Result Delete(Guid id)
    {
        var p = _repo.Get(id);
        if (p is null) return Result.Fail("Profile not found.");
        if (p.IsBuiltIn) return Result.Fail("Built-in profiles cannot be deleted.");
        _repo.Delete(id);
        return Result.Ok("Profile deleted.");
    }

    public Result Activate(Guid id)
    {
        var p = _repo.Get(id);
        if (p is null) return Result.Fail("Profile not found.");
        _repo.DeactivateAll(p.Kind);
        p.IsActive = true;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        _repo.Upsert(p);
        return Result.Ok($"Profile '{p.Name}' activated.");
    }

    public string Export(Guid id)
    {
        var p = _repo.Get(id) ?? throw new InvalidOperationException("Profile not found.");
        return JsonSettingsStore.Serialize(new
        {
            schema = "picxyblox-profile-v1",
            name = p.Name,
            kind = p.Kind.ToString(),
            description = p.Description,
            settings = p.SettingsJson,
            tags = p.Tags
        });
    }

    public Result<Profile> Import(string json)
    {
        if (!JsonSettingsStore.TryValidateJson<Dictionary<string, object>>(json, out var doc, out var err) || doc is null)
            return Result.Fail<Profile>(err);

        var name = doc.TryGetValue("name", out var n) ? n?.ToString() : null;
        var kindStr = doc.TryGetValue("kind", out var k) ? k?.ToString() : nameof(ProfileKind.Custom);
        var settings = doc.TryGetValue("settings", out var s) ? s?.ToString() ?? "{}" : "{}";
        if (string.IsNullOrWhiteSpace(name)) return Result.Fail<Profile>("Imported profile has no name.");
        if (!Enum.TryParse<ProfileKind>(kindStr, out var kind)) kind = ProfileKind.Custom;

        return Create(name, kind, "Imported profile", settings);
    }

    /// <summary>Compares two profiles' settings payloads key-by-key.</summary>
    public List<SnapshotChange> Compare(Guid a, Guid b)
    {
        var pa = _repo.Get(a); var pb = _repo.Get(b);
        if (pa is null || pb is null) return new List<SnapshotChange>();
        var da = JsonSettingsStore.Deserialize<Dictionary<string, string>>(pa.SettingsJson) ?? new();
        var db = JsonSettingsStore.Deserialize<Dictionary<string, string>>(pb.SettingsJson) ?? new();
        var changes = new List<SnapshotChange>();
        foreach (var (key, val) in db)
        {
            da.TryGetValue(key, out var old);
            if (!string.Equals(old, val, StringComparison.Ordinal))
                changes.Add(new SnapshotChange { Key = key, OldValue = old, NewValue = val, SourceModule = pb.Name, OperationStatus = old is null ? "Added" : "Changed" });
        }
        foreach (var (key, old) in da)
        {
            if (!db.ContainsKey(key))
                changes.Add(new SnapshotChange { Key = key, OldValue = old, NewValue = null, SourceModule = pb.Name, OperationStatus = "Removed" });
        }
        return changes;
    }
}
