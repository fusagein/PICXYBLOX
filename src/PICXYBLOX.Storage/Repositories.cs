using Microsoft.Data.Sqlite;
using PICXYBLOX.Domain.Enums;
using PICXYBLOX.Domain.Models;

namespace PICXYBLOX.Storage;

/// <summary>Repository layer over SQLite tables (Repository Pattern).</summary>
public class ProfileRepository
{
    private readonly AppDatabase _db;
    public ProfileRepository(AppDatabase db) => _db = db;

    public List<Profile> GetAll()
    {
        var list = new List<Profile>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,name,kind,description,is_active,is_built_in,created_at,updated_at,settings_json,tags_json FROM profiles ORDER BY name";
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    public Profile? Get(Guid id)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,name,kind,description,is_active,is_built_in,created_at,updated_at,settings_json,tags_json FROM profiles WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        using var r = cmd.ExecuteReader();
        return r.Read() ? Map(r) : null;
    }

    public void Upsert(Profile p)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO profiles(id,name,kind,description,is_active,is_built_in,created_at,updated_at,settings_json,tags_json)
VALUES($id,$name,$kind,$desc,$active,$built,$ca,$ua,$sj,$tj)
ON CONFLICT(id) DO UPDATE SET name=$name,kind=$kind,description=$desc,is_active=$active,
is_built_in=$built,updated_at=$ua,settings_json=$sj,tags_json=$tj";
        cmd.Parameters.AddWithValue("$id", p.Id.ToString());
        cmd.Parameters.AddWithValue("$name", p.Name);
        cmd.Parameters.AddWithValue("$kind", p.Kind.ToString());
        cmd.Parameters.AddWithValue("$desc", p.Description);
        cmd.Parameters.AddWithValue("$active", p.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$built", p.IsBuiltIn ? 1 : 0);
        cmd.Parameters.AddWithValue("$ca", p.CreatedAt.ToString("o"));
        cmd.Parameters.AddWithValue("$ua", p.UpdatedAt.ToString("o"));
        cmd.Parameters.AddWithValue("$sj", p.SettingsJson);
        cmd.Parameters.AddWithValue("$tj", JsonSettingsStore.Serialize(p.Tags));
        cmd.ExecuteNonQuery();
    }

    public void Delete(Guid id)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM profiles WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.ExecuteNonQuery();
    }

    public void DeactivateAll(ProfileKind kind)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE profiles SET is_active=0 WHERE kind=$k";
        cmd.Parameters.AddWithValue("$k", kind.ToString());
        cmd.ExecuteNonQuery();
    }

    private static Profile Map(SqliteDataReader r) => new()
    {
        Id = Guid.Parse(r.GetString(0)),
        Name = r.GetString(1),
        Kind = Enum.Parse<ProfileKind>(r.GetString(2)),
        Description = r.IsDBNull(3) ? "" : r.GetString(3),
        IsActive = r.GetInt64(4) == 1,
        IsBuiltIn = r.GetInt64(5) == 1,
        CreatedAt = DateTimeOffset.Parse(r.GetString(6)),
        UpdatedAt = DateTimeOffset.Parse(r.GetString(7)),
        SettingsJson = r.GetString(8),
        Tags = JsonSettingsStore.Deserialize<Dictionary<string, string>>(r.IsDBNull(9) ? "{}" : r.GetString(9)) ?? new()
    };
}

public class ActivityLogRepository
{
    private readonly AppDatabase _db;
    public ActivityLogRepository(AppDatabase db) => _db = db;

    public void Add(string category, string action, string details, LogLevel level = LogLevel.Info)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO activity_logs(timestamp,category,action,details,level) VALUES($t,$c,$a,$d,$l)";
        cmd.Parameters.AddWithValue("$t", DateTimeOffset.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$c", category);
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", details);
        cmd.Parameters.AddWithValue("$l", level.ToString());
        cmd.ExecuteNonQuery();
    }

    public List<ActivityLogEntry> Query(string? category = null, LogLevel? level = null, DateTimeOffset? from = null, DateTimeOffset? to = null, int limit = 500)
    {
        var list = new List<ActivityLogEntry>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"SELECT id,timestamp,category,action,details,level FROM activity_logs
WHERE ($cat IS NULL OR category=$cat) AND ($lvl IS NULL OR level=$lvl)
AND ($from IS NULL OR timestamp>=$from) AND ($to IS NULL OR timestamp<=$to)
ORDER BY id DESC LIMIT $limit";
        cmd.Parameters.AddWithValue("$cat", (object?)category ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$lvl", (object?)level?.ToString() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$from", (object?)from?.ToString("o") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$to", (object?)to?.ToString("o") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$limit", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ActivityLogEntry
            {
                Id = r.GetInt64(0),
                Timestamp = DateTimeOffset.Parse(r.GetString(1)),
                Category = r.GetString(2),
                Action = r.GetString(3),
                Details = r.IsDBNull(4) ? "" : r.GetString(4),
                Level = Enum.Parse<LogLevel>(r.GetString(5))
            });
        }
        return list;
    }
}

public class BackupRecordRepository
{
    private readonly AppDatabase _db;
    public BackupRecordRepository(AppDatabase db) => _db = db;

    public void Add(BackupRecord rec)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO backup_records(id,file_path,category,description,created_at,size_bytes,is_valid,manifest_json)
VALUES($id,$fp,$cat,$desc,$ca,$sz,$valid,$mj)";
        cmd.Parameters.AddWithValue("$id", rec.Id.ToString());
        cmd.Parameters.AddWithValue("$fp", rec.FilePath);
        cmd.Parameters.AddWithValue("$cat", rec.Category.ToString());
        cmd.Parameters.AddWithValue("$desc", rec.Description);
        cmd.Parameters.AddWithValue("$ca", rec.CreatedAt.ToString("o"));
        cmd.Parameters.AddWithValue("$sz", rec.SizeBytes);
        cmd.Parameters.AddWithValue("$valid", rec.IsValid ? 1 : 0);
        cmd.Parameters.AddWithValue("$mj", rec.Manifest is null ? "{}" : JsonSettingsStore.Serialize(rec.Manifest));
        cmd.ExecuteNonQuery();
    }

    public List<BackupRecord> GetAll()
    {
        var list = new List<BackupRecord>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,file_path,category,description,created_at,size_bytes,is_valid,manifest_json FROM backup_records ORDER BY created_at DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new BackupRecord
            {
                Id = Guid.Parse(r.GetString(0)),
                FilePath = r.GetString(1),
                Category = Enum.Parse<BackupCategory>(r.GetString(2)),
                Description = r.GetString(3),
                CreatedAt = DateTimeOffset.Parse(r.GetString(4)),
                SizeBytes = r.GetInt64(5),
                IsValid = r.GetInt64(6) == 1,
                Manifest = JsonSettingsStore.Deserialize<BackupManifest>(r.GetString(7))
            });
        }
        return list;
    }

    public void Delete(Guid id)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM backup_records WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.ExecuteNonQuery();
    }
}

public class SnapshotRepository
{
    private readonly AppDatabase _db;
    public SnapshotRepository(AppDatabase db) => _db = db;

    public void Add(Snapshot snap)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO snapshots(id,name,created_at,source_module,values_json) VALUES($id,$n,$ca,$sm,$vj)";
        cmd.Parameters.AddWithValue("$id", snap.Id.ToString());
        cmd.Parameters.AddWithValue("$n", snap.Name);
        cmd.Parameters.AddWithValue("$ca", snap.CreatedAt.ToString("o"));
        cmd.Parameters.AddWithValue("$sm", snap.SourceModule);
        cmd.Parameters.AddWithValue("$vj", JsonSettingsStore.Serialize(snap.Values));
        cmd.ExecuteNonQuery();
    }

    public List<Snapshot> GetAll()
    {
        var list = new List<Snapshot>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,name,created_at,source_module,values_json FROM snapshots ORDER BY created_at DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Snapshot
            {
                Id = Guid.Parse(r.GetString(0)),
                Name = r.GetString(1),
                CreatedAt = DateTimeOffset.Parse(r.GetString(2)),
                SourceModule = r.GetString(3),
                Values = JsonSettingsStore.Deserialize<Dictionary<string, string>>(r.GetString(4)) ?? new()
            });
        }
        return list;
    }

    public void Delete(Guid id)
    {
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM snapshots WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        cmd.ExecuteNonQuery();
    }

    public void AddChanges(Guid snapshotId, IEnumerable<SnapshotChange> changes)
    {
        using var c = _db.Open();
        foreach (var ch in changes)
        {
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO snapshot_changes(snapshot_id,key,old_value,new_value,timestamp,source_module,operation_status) VALUES($s,$k,$o,$n,$t,$m,$st)";
            cmd.Parameters.AddWithValue("$s", snapshotId.ToString());
            cmd.Parameters.AddWithValue("$k", ch.Key);
            cmd.Parameters.AddWithValue("$o", (object?)ch.OldValue ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$n", (object?)ch.NewValue ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$t", ch.Timestamp.ToString("o"));
            cmd.Parameters.AddWithValue("$m", ch.SourceModule);
            cmd.Parameters.AddWithValue("$st", ch.OperationStatus);
            cmd.ExecuteNonQuery();
        }
    }

    public List<SnapshotChange> GetChanges(Guid snapshotId)
    {
        var list = new List<SnapshotChange>();
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT key,old_value,new_value,timestamp,source_module,operation_status FROM snapshot_changes WHERE snapshot_id=$s ORDER BY id";
        cmd.Parameters.AddWithValue("$s", snapshotId.ToString());
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new SnapshotChange
            {
                Key = r.GetString(0),
                OldValue = r.IsDBNull(1) ? null : r.GetString(1),
                NewValue = r.IsDBNull(2) ? null : r.GetString(2),
                Timestamp = DateTimeOffset.Parse(r.GetString(3)),
                SourceModule = r.GetString(4),
                OperationStatus = r.GetString(5)
            });
        }
        return list;
    }
}
