using Microsoft.Data.Sqlite;
using System.Text.Json;
using AirToolkit.Models;
using AirToolkit.Services;

namespace AirToolkit.Data;

/// <summary>Versioned, transactional local persistence. No document bytes are stored here.</summary>
public sealed class AppDataStore
{
    private const int CurrentSchemaVersion = 2;
    private readonly string _connectionString;
    private readonly SemaphoreSlim _gate = new(1, 1);
    public string DatabasePath { get; }

    public AppDataStore(string? databasePath = null)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AirToolkit");
        DatabasePath = string.IsNullOrWhiteSpace(databasePath) ? Path.Combine(folder, "airtoolkit.db") : Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath, Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared, Pooling = true, DefaultTimeout = 8
        }.ToString();
        InitializeWithRecovery();
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_connectionString);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys=ON; PRAGMA busy_timeout=8000; PRAGMA synchronous=NORMAL;";
        cmd.ExecuteNonQuery();
        return c;
    }

    private void InitializeWithRecovery()
    {
        try { Initialize(); }
        catch (Exception ex) when (ex is InvalidDataException || ex is SqliteException sqliteError && IsCorruption(sqliteError))
        {
            try
            {
                SqliteConnection.ClearAllPools();
                var backup = DatabasePath + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..6];
                if (File.Exists(DatabasePath)) File.Move(DatabasePath, backup, true);
                if (File.Exists(DatabasePath + "-wal")) File.Move(DatabasePath + "-wal", backup + "-wal", true);
                if (File.Exists(DatabasePath + "-shm")) File.Move(DatabasePath + "-shm", backup + "-shm", true);
                Initialize();
                AirToolkit.Services.AppLogger.Warning("The local database was corrupt; a backup was retained at " + backup);
            }
            catch (Exception recoveryError)
            {
                AirToolkit.Services.AppLogger.Error("Local database recovery failed", recoveryError);
                throw;
            }
        }
    }

    private static bool IsCorruption(SqliteException ex) =>
        ex.SqliteErrorCode == 11 || ex.SqliteErrorCode == 26 ||
        ex.Message.Contains("malformed", StringComparison.OrdinalIgnoreCase) ||
        ex.Message.Contains("not a database", StringComparison.OrdinalIgnoreCase);

    private void Initialize()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL;";
        cmd.ExecuteNonQuery();

        using var tx = c.BeginTransaction();
        var version = 0;
        using (var versionCmd = c.CreateCommand())
        {
            versionCmd.Transaction = tx;
            versionCmd.CommandText = "PRAGMA user_version;";
            version = Convert.ToInt32(versionCmd.ExecuteScalar());
        }

        if (version > CurrentSchemaVersion)
            throw new InvalidOperationException($"AirToolkit database schema {version} is newer than this application supports ({CurrentSchemaVersion}).");

        if (version < 1)
        {
            using var migration = c.CreateCommand();
            migration.Transaction = tx;
            migration.CommandText = @"
CREATE TABLE IF NOT EXISTS Settings (Key TEXT PRIMARY KEY NOT NULL, Value TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS RecentActivity (
 Id INTEGER PRIMARY KEY AUTOINCREMENT,
 OperationType TEXT NOT NULL,
 InputFilesJson TEXT NOT NULL DEFAULT '[]',
 OutputFileName TEXT NOT NULL DEFAULT '',
 ProcessedAt TEXT NOT NULL,
 FileLocation TEXT NOT NULL DEFAULT '',
 Result TEXT NOT NULL DEFAULT 'Success');
CREATE INDEX IF NOT EXISTS IX_RecentActivity_ProcessedAt ON RecentActivity(ProcessedAt DESC);
PRAGMA user_version=1;";
            migration.ExecuteNonQuery();
            version = 1;
        }

        if (version < 2)
        {
            using var migration = c.CreateCommand();
            migration.Transaction = tx;
            migration.CommandText = @"
ALTER TABLE RecentActivity ADD COLUMN OutputFilesJson TEXT NOT NULL DEFAULT '[]';
ALTER TABLE RecentActivity ADD COLUMN ErrorMessage TEXT NOT NULL DEFAULT '';
CREATE INDEX IF NOT EXISTS IX_RecentActivity_Result ON RecentActivity(Result);
PRAGMA user_version=2;";
            migration.ExecuteNonQuery();
        }

        using (var integrity = c.CreateCommand())
        {
            integrity.Transaction = tx;
            integrity.CommandText = "PRAGMA quick_check;";
            var integrityResult = Convert.ToString(integrity.ExecuteScalar());
            if (!string.Equals(integrityResult, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("SQLite integrity check failed: " + integrityResult);
        }
        tx.Commit();
    }

    public AppSettings LoadSettings()
    {
        _gate.Wait();
        try
        {
            using var c = Open(); using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Value FROM Settings WHERE Key='AppSettings' LIMIT 1";
            var json = cmd.ExecuteScalar() as string;
            if (string.IsNullOrWhiteSpace(json)) return new AppSettings();
            try { return SettingsValidator.Normalize(JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings()); }
            catch (JsonException ex)
            {
                AirToolkit.Services.AppLogger.Warning("Saved settings were invalid; defaults were loaded. " + ex.Message);
                return new AppSettings();
            }
        }
        finally { _gate.Release(); }
    }

    public void SaveSettings(AppSettings settings)
    {
        var normalized = SettingsValidator.Normalize(settings);
        var json = JsonSerializer.Serialize(normalized);
        _gate.Wait();
        try
        {
            using var c = Open(); using var tx = c.BeginTransaction();
            using var cmd = c.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Settings(Key,Value) VALUES('AppSettings',$value) ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value";
            cmd.Parameters.AddWithValue("$value", json); cmd.ExecuteNonQuery(); tx.Commit();
        }
        finally { _gate.Release(); }
    }

    public long AddActivity(RecentActivity item)
    {
        _gate.Wait();
        try
        {
            using var c = Open(); using var tx = c.BeginTransaction();
            using var cmd = c.CreateCommand(); cmd.Transaction = tx;
            cmd.CommandText = @"INSERT INTO RecentActivity(OperationType,InputFilesJson,OutputFileName,ProcessedAt,FileLocation,Result,OutputFilesJson,ErrorMessage)
VALUES($type,$inputs,$name,$date,$path,$result,$outputs,$error); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$type", item.OperationType);
            cmd.Parameters.AddWithValue("$inputs", item.InputFilesJson);
            cmd.Parameters.AddWithValue("$name", item.OutputFileName);
            cmd.Parameters.AddWithValue("$date", item.ProcessedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$path", item.FileLocation);
            cmd.Parameters.AddWithValue("$result", item.Result);
            cmd.Parameters.AddWithValue("$outputs", item.OutputFilesJson);
            cmd.Parameters.AddWithValue("$error", item.ErrorMessage);
            var id = Convert.ToInt64(cmd.ExecuteScalar());
            using var trim = c.CreateCommand(); trim.Transaction = tx;
            trim.CommandText = "DELETE FROM RecentActivity WHERE Id NOT IN (SELECT Id FROM RecentActivity ORDER BY ProcessedAt DESC, Id DESC LIMIT 100)";
            trim.ExecuteNonQuery(); tx.Commit();
            return id;
        }
        finally { _gate.Release(); }
    }

    public List<RecentActivity> LoadRecent(int limit = 100)
    {
        _gate.Wait();
        try
        {
            var list = new List<RecentActivity>(); using var c = Open(); using var cmd = c.CreateCommand();
            cmd.CommandText = @"SELECT Id,OperationType,InputFilesJson,OutputFileName,ProcessedAt,FileLocation,Result,OutputFilesJson,ErrorMessage
FROM RecentActivity ORDER BY ProcessedAt DESC, Id DESC LIMIT $limit";
            cmd.Parameters.AddWithValue("$limit", Math.Clamp(limit, 1, 1000));
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var date = DateTime.TryParse(r.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed) ? parsed : DateTime.Now;
                var outputPaths = r.GetString(7);
                if (string.IsNullOrWhiteSpace(outputPaths) || outputPaths == "[]")
                    outputPaths = JsonSerializer.Serialize(string.IsNullOrWhiteSpace(r.GetString(5)) ? Array.Empty<string>() : new[] { r.GetString(5) });
                var name = r.GetString(3);
                list.Add(new RecentActivity
                {
                    Id = r.GetInt64(0), OperationType = r.GetString(1), InputFilesJson = r.GetString(2),
                    OutputFileName = name, FileName = name, Action = r.GetString(1), ProcessedAt = date,
                    TimeLabel = date.ToString("g"), FileLocation = r.GetString(5), Result = r.GetString(6),
                    OutputFilesJson = outputPaths, ErrorMessage = r.GetString(8)
                });
            }
            return list;
        }
        finally { _gate.Release(); }
    }

    public int GetRecentActivityCount()
    {
        _gate.Wait();
        try
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM RecentActivity";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        finally { _gate.Release(); }
    }

    public void ClearHistory()
    {
        _gate.Wait();
        try
        {
            using var c = Open();
            using (var tx = c.BeginTransaction())
            using (var cmd = c.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "DELETE FROM RecentActivity";
                cmd.ExecuteNonQuery();
                tx.Commit();
            }
            // Checkpoint the WAL so cleared rows are not left pending in the sidecar file.
            try
            {
                using var checkpoint = c.CreateCommand();
                checkpoint.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                checkpoint.ExecuteNonQuery();
            }
            catch (SqliteException ex)
            {
                // The DELETE transaction is already committed; checkpoint failure must not
                // make the UI report that history deletion itself failed.
                AppLogger.Warning("Activity history was cleared, but the SQLite WAL checkpoint could not complete: " + ex.Message, "Privacy");
            }
        }
        finally { _gate.Release(); }
    }
}
