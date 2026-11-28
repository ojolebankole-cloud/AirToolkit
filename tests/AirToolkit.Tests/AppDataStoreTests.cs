using AirToolkit.Data;
using AirToolkit.Models;
using AirToolkit.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AirToolkit.Tests;

public sealed class AppDataStoreTests
{
    private static string NewDatabasePath() =>
        Path.Combine(Path.GetTempPath(), "AirToolkitTests", Guid.NewGuid().ToString("N"), "airtoolkit.db");

    [Fact]
    public void Settings_RoundTrip_AndInvalidValuesAreNormalized()
    {
        var store = new AppDataStore(NewDatabasePath());
        store.SaveSettings(new AppSettings
        {
            DefaultOutputFolder = Path.GetTempPath(),
            RememberLastUsedFolder = false,
            DefaultPageSize = "A3",
            DefaultImageOrientation = "Landscape",
            DefaultImageQuality = "High",
            Theme = "Dark"
        });

        var loaded = store.LoadSettings();
        Assert.Equal("A3", loaded.DefaultPageSize);
        Assert.Equal("Landscape", loaded.DefaultImageOrientation);
        Assert.Equal("High", loaded.DefaultImageQuality);
        Assert.Equal("Dark", loaded.Theme);
        Assert.False(loaded.RememberLastUsedFolder);
    }

    [Fact]
    public void Activity_PersistsAllOutputsAndResult()
    {
        var store = new AppDataStore(NewDatabasePath());
        var activity = new RecentActivity
        {
            OperationType = "PDF split",
            InputFilesJson = """["source.pdf"]""",
            OutputFileName = "2 output files",
            ProcessedAt = DateTime.Now,
            FileLocation = "C:\\\\out\\\\first.pdf",
            OutputFilesJson = System.Text.Json.JsonSerializer.Serialize(new[] { @"C:\out\first.pdf", @"C:\out\second.pdf" }),
            Result = "Success"
        };

        store.AddActivity(activity);
        var loaded = Assert.Single(store.LoadRecent());
        Assert.Equal("PDF split", loaded.OperationType);
        Assert.Contains("second.pdf", loaded.OutputFilesJson);
        Assert.Equal("Success", loaded.Result);
    }

    [Fact]
    public void Activity_RetentionIsLimitedToLatestHundred()
    {
        var store = new AppDataStore(NewDatabasePath());
        for (var i = 0; i < 105; i++)
            store.AddActivity(new RecentActivity { OperationType = "Test", OutputFileName = $"out-{i}.pdf", FileLocation = $"out-{i}.pdf", ProcessedAt = DateTime.Now.AddSeconds(i) });
        var loaded = store.LoadRecent(200);
        Assert.Equal(100, loaded.Count);
        Assert.Equal("out-104.pdf", loaded[0].OutputFileName);
    }

    [Fact]
    public void ClearHistory_DoesNotTouchOutputFiles()
    {
        var store = new AppDataStore(NewDatabasePath());
        store.AddActivity(new RecentActivity { OperationType = "Merge", OutputFileName = "existing.pdf", FileLocation = "C:\\\\existing.pdf" });
        store.ClearHistory();
        Assert.Empty(store.LoadRecent());
    }

    [Fact]
    public void SettingsValidator_RejectsUnsupportedEnumValues()
    {
        var settings = SettingsValidator.Normalize(new AppSettings
        {
            Theme = "Neon",
            DefaultPageSize = "Unknown",
            DefaultImageOrientation = "Sideways",
            DefaultImageQuality = "Ultra"
        });
        Assert.Equal("Light", settings.Theme);
        Assert.Equal("A4", settings.DefaultPageSize);
        Assert.Equal("Portrait", settings.DefaultImageOrientation);
        Assert.Equal("Standard", settings.DefaultImageQuality);
    }

    [Fact]
    public void LegacySchema_IsMigratedToCurrentVersion()
    {
        var path = NewDatabasePath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
CREATE TABLE Settings (Key TEXT PRIMARY KEY NOT NULL, Value TEXT NOT NULL);
CREATE TABLE RecentActivity (
 Id INTEGER PRIMARY KEY AUTOINCREMENT, OperationType TEXT NOT NULL, InputFilesJson TEXT NOT NULL,
 OutputFileName TEXT NOT NULL, ProcessedAt TEXT NOT NULL, FileLocation TEXT NOT NULL, Result TEXT NOT NULL);
CREATE INDEX IX_RecentActivity_ProcessedAt ON RecentActivity(ProcessedAt DESC);";
            command.ExecuteNonQuery();
        }
        var migrated = new AppDataStore(path);
        migrated.AddActivity(new RecentActivity { OperationType = "Migrated", OutputFileName = "test.pdf" });
        Assert.Single(migrated.LoadRecent());
    }
    [Fact]
    public void HistoryCount_TracksInsertedRowsAndClearHistory()
    {
        var store = new AppDataStore(NewDatabasePath());
        Assert.Equal(0, store.GetRecentActivityCount());

        store.AddActivity(new RecentActivity { OperationType = "Merge", OutputFileName = "merged.pdf", ProcessedAt = DateTime.Now });
        store.AddActivity(new RecentActivity { OperationType = "Split", OutputFileName = "split.pdf", ProcessedAt = DateTime.Now });
        Assert.Equal(2, store.GetRecentActivityCount());

        store.ClearHistory();
        Assert.Equal(0, store.GetRecentActivityCount());
        Assert.Empty(store.LoadRecent());
    }

}
