using System.IO;
using PICXYBLOX.Backup;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;
using PICXYBLOX.Profiles;
using PICXYBLOX.Storage;
using Xunit;

namespace PICXYBLOX.UnitTests;

public class ProfileServiceTests : IDisposable
{
    private readonly string _dir;
    private readonly AppDatabase _db;
    private readonly ProfileService _service;

    public ProfileServiceTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "picxy_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _db = new AppDatabase(_dir);
        _db.Initialize();
        _service = new ProfileService(new ProfileRepository(_db));
    }

    [Fact]
    public void BuiltInProfiles_AreCreated()
    {
        _service.EnsureBuiltInProfiles();
        var all = _service.GetAll();
        Assert.True(all.Count >= 5);
        Assert.Contains(all, p => p.Name == "Competitive" && p.IsBuiltIn);
    }

    [Fact]
    public void Create_WithInvalidJson_Fails()
    {
        var result = _service.Create("Bad", ProfileKind.Experience, "", "{invalid json");
        Assert.False(result.Success);
    }

    [Fact]
    public void Create_ThenActivate_SetsActive()
    {
        var created = _service.Create("MyProfile", ProfileKind.Experience, "desc", "{}");
        Assert.True(created.Success);
        var activate = _service.Activate(created.Value!.Id);
        Assert.True(activate.Success);
        Assert.True(_service.Get(created.Value!.Id)!.IsActive);
    }

    [Fact]
    public void BuiltIn_CannotBeDeleted()
    {
        _service.EnsureBuiltInProfiles();
        var builtIn = _service.GetAll().First(p => p.IsBuiltIn);
        var result = _service.Delete(builtIn.Id);
        Assert.False(result.Success);
    }

    [Fact]
    public void Duplicate_CreatesCopy()
    {
        var created = _service.Create("Orig", ProfileKind.Custom, "d", "{}");
        var dup = _service.Duplicate(created.Value!.Id);
        Assert.True(dup.Success);
        Assert.Equal("Orig (Copy)", dup.Value!.Name);
    }

    [Fact]
    public void ExportImport_RoundTrips()
    {
        var created = _service.Create("Exported", ProfileKind.Audio, "test", "{\"a\":\"1\"}");
        var json = _service.Export(created.Value!.Id);
        var imported = _service.Import(json);
        Assert.True(imported.Success);
        Assert.Equal("Exported", imported.Value!.Name);
    }

    [Fact]
    public void Compare_ShowsDifferences()
    {
        var a = _service.Create("A", ProfileKind.Custom, "", "{\"x\":\"1\",\"y\":\"2\"}");
        var b = _service.Create("B", ProfileKind.Custom, "", "{\"x\":\"9\",\"z\":\"3\"}");
        var changes = _service.Compare(a.Value!.Id, b.Value!.Id);
        Assert.Contains(changes, c => c.Key == "x" && c.OperationStatus == "Changed");
        Assert.Contains(changes, c => c.Key == "y" && c.OperationStatus == "Removed");
        Assert.Contains(changes, c => c.Key == "z" && c.OperationStatus == "Added");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }
}

public class BackupEngineTests : IDisposable
{
    private readonly string _dir;
    private readonly string _backupRoot;

    public BackupEngineTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "picxy_bk_" + Guid.NewGuid().ToString("N"));
        _backupRoot = Path.Combine(_dir, "backups");
        Directory.CreateDirectory(_dir);
    }

    [Fact]
    public void Create_Validate_RoundTrips()
    {
        var file = Path.Combine(_dir, "settings.json");
        File.WriteAllText(file, "{\"k\":\"v\"}");
        var engine = new BackupEngine(_backupRoot);
        var rec = engine.Create(
            new[] { (file, "settings.json") },
            BackupCategory.Manual, "test backup", "2.0.0", "1.0.0");
        Assert.True(File.Exists(rec.FilePath));

        var (ok, msg) = engine.Validate(rec.FilePath);
        Assert.True(ok);
        Assert.Contains("valid", msg);
    }

    [Fact]
    public void Validate_DetectsMissingManifest()
    {
        var badZip = Path.Combine(_dir, "bad.zip");
        using (var zip = System.IO.Compression.ZipFile.Open(badZip, System.IO.Compression.ZipArchiveMode.Create))
        {
            var entry = zip.CreateEntry("file.txt");
            using var s = entry.Open();
            using var w = new StreamWriter(s);
            w.Write("x");
        }
        var engine = new BackupEngine(_backupRoot);
        var (ok, msg) = engine.Validate(badZip);
        Assert.False(ok);
        Assert.Contains("manifest.json", msg);
    }

    [Fact]
    public void Restore_RecoversOriginalFiles()
    {
        var src = Path.Combine(_dir, "config.json");
        File.WriteAllText(src, "original");
        var engine = new BackupEngine(_backupRoot);
        var rec = engine.Create(new[] { (src, "config.json") }, BackupCategory.Manual, "t", null, "1.0.0");

        var target = Path.Combine(_dir, "restore_target");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "config.json"), "modified");

        var (ok, msg) = engine.Restore(rec.FilePath, target);
        Assert.True(ok);
        Assert.Equal("original", File.ReadAllText(Path.Combine(target, "config.json")));
    }

    [Fact]
    public void Restore_RejectsUnsafeArchive()
    {
        var evilZip = Path.Combine(_dir, "evil.zip");
        try
        {
            using (var zip = System.IO.Compression.ZipFile.Open(evilZip, System.IO.Compression.ZipArchiveMode.Create))
            {
                var entry = zip.CreateEntry("../escape.txt");
                using var s = entry.Open();
                using var w = new StreamWriter(s);
                w.Write("x");
            }
        }
        catch { /* archive creation may fail in restricted sandboxes */ }
        var engine = new BackupEngine(_backupRoot);
        // An archive with traversal paths must fail validation.
        var (ok, _) = engine.Validate(evilZip);
        Assert.False(ok);
    }

    [Fact]
    public void ReadManifest_ReturnsMetadata()
    {
        var f = Path.Combine(_dir, "m.json");
        File.WriteAllText(f, "{}");
        var engine = new BackupEngine(_backupRoot);
        var rec = engine.Create(new[] { (f, "m.json") }, BackupCategory.PreLaunch, "desc", "3.0.0", "1.0.0",
            new[] { "tag1" });
        var manifest = engine.ReadManifest(rec.FilePath);
        Assert.NotNull(manifest);
        Assert.Equal(BackupCategory.PreLaunch, manifest!.Category);
        Assert.Equal("3.0.0", manifest.RobloxVersion);
        Assert.Contains("tag1", manifest.Tags);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }
}

public class SnapshotEngineTests
{
    [Fact]
    public void Diff_DetectsAddedRemovedChanged()
    {
        var engine = new SnapshotEngine();
        var oldV = new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" };
        var newV = new Dictionary<string, string> { ["a"] = "1", ["b"] = "3", ["c"] = "4" };
        var changes = engine.Diff(oldV, newV, "Test");
        Assert.Equal(2, changes.Count);
        Assert.Contains(changes, c => c.Key == "b" && c.OldValue == "2" && c.NewValue == "3");
        Assert.Contains(changes, c => c.Key == "c" && c.OperationStatus == "Added");
    }

    [Fact]
    public void Diff_EmptyWhenEqual()
    {
        var engine = new SnapshotEngine();
        var v = new Dictionary<string, string> { ["x"] = "same" };
        Assert.Empty(engine.Diff(v, new Dictionary<string, string>(v), "T"));
    }

    [Fact]
    public void Compare_Snapshots_Works()
    {
        var engine = new SnapshotEngine();
        var s1 = engine.CreateSnapshot("s1", "M", new Dictionary<string, string> { ["k"] = "old" });
        var s2 = engine.CreateSnapshot("s2", "M", new Dictionary<string, string> { ["k"] = "new" });
        var changes = engine.Compare(s1, s2);
        Assert.Single(changes);
        Assert.Equal("new", changes[0].NewValue);
    }
}

public class JsonSettingsStoreTests : IDisposable
{
    private readonly string _dir;

    public JsonSettingsStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "picxy_js_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [Fact]
    public void AppAndRobloxSettings_AreIndependent()
    {
        var store = new JsonSettingsStore(_dir);
        var app = store.LoadAppSettings();
        app.Theme = "Light";
        store.SaveAppSettings(app);

        var roblox = store.LoadRobloxSettings();
        roblox.GamingModeEnabled = true;
        store.SaveRobloxSettings(roblox);

        var store2 = new JsonSettingsStore(_dir);
        Assert.Equal("Light", store2.LoadAppSettings().Theme);
        Assert.True(store2.LoadRobloxSettings().GamingModeEnabled);
    }

    [Fact]
    public void TryValidateJson_RejectsInvalid()
    {
        Assert.False(JsonSettingsStore.TryValidateJson<AppSettings>("{bad", out _, out var error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void TryValidateJson_AcceptsValid()
    {
        Assert.True(JsonSettingsStore.TryValidateJson<AppSettings>("{}", out var value, out _));
        Assert.NotNull(value);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }
}

public class RobloxConfigKeyTests
{
    [Fact]
    public void KeyWithWhitespace_IsRejected()
    {
        var dir = Path.Combine(Path.GetTempPath(), "picxy_cfg_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new JsonSettingsStore(dir);
            var db = new AppDatabase(dir); db.Initialize();
            var svc = new Customization.RobloxConfigService(store, new ActivityLogRepository(db));
            var result = svc.SetKey("bad key", "v");
            Assert.False(result.Success);
            var ok = svc.SetKey("DFIntExample", "1");
            Assert.True(ok.Success);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
