using System.IO;
using Microsoft.Data.Sqlite;
using PICXYBLOX.Core;

namespace PICXYBLOX.Storage;

/// <summary>SQLite database with schema migrations and transaction support.</summary>
public class AppDatabase : IDisposable
{
    private readonly string _connectionString;
    public string DatabasePath { get; }

    public AppDatabase(string? dataDirectory = null)
    {
        var dir = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppConstants.DataFolderName);
        Directory.CreateDirectory(dir);
        DatabasePath = Path.Combine(dir, "picxyblox.db");
        _connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, Mode = SqliteOpenMode.ReadWriteCreate }.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        using var connection = Open();
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS schema_version (version INTEGER PRIMARY KEY, applied_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS profiles (
  id TEXT PRIMARY KEY, name TEXT NOT NULL, kind TEXT NOT NULL, description TEXT,
  is_active INTEGER NOT NULL DEFAULT 0, is_built_in INTEGER NOT NULL DEFAULT 0,
  created_at TEXT NOT NULL, updated_at TEXT NOT NULL, settings_json TEXT NOT NULL, tags_json TEXT);
CREATE TABLE IF NOT EXISTS backup_records (
  id TEXT PRIMARY KEY, file_path TEXT NOT NULL, category TEXT NOT NULL, description TEXT,
  created_at TEXT NOT NULL, size_bytes INTEGER NOT NULL, is_valid INTEGER NOT NULL DEFAULT 1, manifest_json TEXT);
CREATE TABLE IF NOT EXISTS snapshots (
  id TEXT PRIMARY KEY, name TEXT NOT NULL, created_at TEXT NOT NULL, source_module TEXT, values_json TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS snapshot_changes (
  id INTEGER PRIMARY KEY AUTOINCREMENT, snapshot_id TEXT, key TEXT NOT NULL,
  old_value TEXT, new_value TEXT, timestamp TEXT NOT NULL, source_module TEXT, operation_status TEXT);
CREATE TABLE IF NOT EXISTS activity_logs (
  id INTEGER PRIMARY KEY AUTOINCREMENT, timestamp TEXT NOT NULL, category TEXT NOT NULL,
  action TEXT NOT NULL, details TEXT, level TEXT NOT NULL DEFAULT 'Info');
CREATE TABLE IF NOT EXISTS launch_history (
  id INTEGER PRIMARY KEY AUTOINCREMENT, timestamp TEXT NOT NULL, roblox_version TEXT,
  profile_used TEXT, success INTEGER NOT NULL, message TEXT);
CREATE TABLE IF NOT EXISTS optimization_history (
  id INTEGER PRIMARY KEY AUTOINCREMENT, timestamp TEXT NOT NULL, preset TEXT NOT NULL,
  operation_id TEXT NOT NULL, success INTEGER NOT NULL, details TEXT, rolled_back INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS sessions (
  id TEXT PRIMARY KEY, started_at TEXT NOT NULL, ended_at TEXT, roblox_version TEXT, profile_name TEXT, notes TEXT);
CREATE TABLE IF NOT EXISTS sync_records (
  id TEXT PRIMARY KEY, provider_name TEXT NOT NULL, item_kind TEXT NOT NULL, item_id TEXT NOT NULL,
  status TEXT NOT NULL, timestamp TEXT NOT NULL, detail TEXT);
CREATE TABLE IF NOT EXISTS extension_records (
  id TEXT PRIMARY KEY, manifest_json TEXT NOT NULL, install_path TEXT NOT NULL,
  enabled INTEGER NOT NULL DEFAULT 0, load_failed INTEGER NOT NULL DEFAULT 0, last_error TEXT);
CREATE TABLE IF NOT EXISTS font_favorites (family TEXT PRIMARY KEY, created_at TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS font_collections (id TEXT PRIMARY KEY, name TEXT NOT NULL, fonts_json TEXT NOT NULL);";
            cmd.ExecuteNonQuery();
        }
        // Record schema version idempotently.
        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "INSERT OR IGNORE INTO schema_version(version, applied_at) VALUES (1, $t)";
            cmd.Parameters.AddWithValue("$t", DateTimeOffset.UtcNow.ToString("o"));
            cmd.ExecuteNonQuery();
        }
    }

    public void ExecuteInTransaction(Action<SqliteConnection, SqliteTransaction> action)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction();
        try
        {
            action(connection, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public void Dispose() { /* connections are short-lived */ }
}
