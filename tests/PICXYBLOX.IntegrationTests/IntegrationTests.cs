using System.IO;
using PICXYBLOX.Backup;
using PICXYBLOX.Storage;
using Xunit;

namespace PICXYBLOX.IntegrationTests;

/// <summary>Integration tests: database migrations, file system operations, backup integrity.</summary>
public class DatabaseIntegrationTests : IDisposable
{
    private readonly string _dir;

    public DatabaseIntegrationTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "picxy_int_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [Fact]
    public void Initialize_CreatesSchema_AndIsIdempotent()
    {
        var db = new AppDatabase(_dir);
        db.Initialize();
        db.Initialize(); // second run must not throw

        Assert.True(File.Exists(db.DatabasePath));

        using var conn = db.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM schema_version";
        var count = Convert.ToInt64(cmd.ExecuteScalar());
        Assert.True(count >= 1);
    }

    [Fact]
    public void ActivityLog_PersistsAcrossConnections()
    {
        var db = new AppDatabase(_dir);
        db.Initialize();
        var repo = new ActivityLogRepository(db);
        repo.Add("Test", "Action", "details here", Domain.Enums.LogLevel.Info);

        var db2 = new AppDatabase(_dir);
        var repo2 = new ActivityLogRepository(db2);
        var entries = repo2.Query(category: "Test");
        Assert.Single(entries);
        Assert.Equal("Action", entries[0].Action);
    }

    [Fact]
    public void Transaction_RollsBack_OnFailure()
    {
        var db = new AppDatabase(_dir);
        db.Initialize();
        Assert.ThrowsAny<Exception>(() =>
        {
            db.ExecuteInTransaction((conn, tx) =>
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = "INSERT INTO activity_logs(timestamp,category,action,details,level) VALUES('t','c','a','d','Info')";
                    cmd.ExecuteNonQuery();
                }
                throw new InvalidOperationException("forced failure");
            });
        });

        var repo = new ActivityLogRepository(db);
        Assert.Empty(repo.Query(category: "c"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }
}

public class BackupIntegrityTests : IDisposable
{
    private readonly string _dir;

    public BackupIntegrityTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "picxy_bi_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [Fact]
    public void CorruptedArchive_IsDetected()
    {
        var src = Path.Combine(_dir, "data.json");
        File.WriteAllText(src, "{\"a\":1}");
        var engine = new BackupEngine(Path.Combine(_dir, "backups"));
        var rec = engine.Create(new[] { (src, "data.json") }, Domain.Enums.BackupCategory.Manual, "t", null, "1.0.0");

        // Corrupt the archive bytes.
        var bytes = File.ReadAllBytes(rec.FilePath);
        for (int i = 40; i < Math.Min(80, bytes.Length); i++) bytes[i] ^= 0xFF;
        File.WriteAllBytes(rec.FilePath, bytes);

        var (ok, _) = engine.Validate(rec.FilePath);
        Assert.False(ok);
    }

    [Fact]
    public void SelectiveRestore_OnlyRestoresRequestedPaths()
    {
        var f1 = Path.Combine(_dir, "one.json"); File.WriteAllText(f1, "1");
        var f2 = Path.Combine(_dir, "two.json"); File.WriteAllText(f2, "2");
        var engine = new BackupEngine(Path.Combine(_dir, "backups"));
        var rec = engine.Create(new[] { (f1, "one.json"), (f2, "two.json") },
            Domain.Enums.BackupCategory.Selective, "t", null, "1.0.0");

        var target = Path.Combine(_dir, "target");
        Directory.CreateDirectory(target);
        var (ok, _) = engine.Restore(rec.FilePath, target, new[] { "one.json" });
        Assert.True(ok);
        Assert.True(File.Exists(Path.Combine(target, "one.json")));
        Assert.False(File.Exists(Path.Combine(target, "two.json")));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }
}
