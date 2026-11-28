using System.Collections.ObjectModel;
using System.Text.Json;
using AirToolkit.Data;
using AirToolkit.Models;

namespace AirToolkit.Services;

/// <summary>Application session facade retained for existing views; persistence is delegated to AppDataStore.</summary>
public static class AppSession
{
    public static AppDataStore Store { get; private set; } = null!;
    public static AppSettings Settings { get; private set; } = new();
    public static ObservableCollection<RecentActivity> RecentItems { get; } = new();

    public static void Initialize()
    {
        Store = new AppDataStore();
        Settings = SettingsValidator.Normalize(Store.LoadSettings());
        RecentItems.Clear();
        foreach (var item in Store.LoadRecent()) RecentItems.Add(item);
        AppLogger.Info("Application session initialized", "Startup");
    }

    public static void SaveSettings()
    {
        Settings = SettingsValidator.Normalize(Settings);
        try { Store.SaveSettings(Settings); }
        catch (Exception ex) { AppLogger.Error("Could not save application settings", ex, "Storage"); throw; }
    }

    public static string GetInitialOutputFolder()
    {
        var candidate = Settings.RememberLastUsedFolder && Directory.Exists(Settings.LastUsedFolder)
            ? Settings.LastUsedFolder : Settings.DefaultOutputFolder;
        if (!Directory.Exists(candidate))
        {
            AppLogger.Warning("Configured output folder is unavailable; falling back to Documents.", "Settings");
            candidate = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }
        return candidate;
    }

    public static void RememberOutputFolder(string path)
    {
        var folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
        if (Settings.RememberLastUsedFolder && !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
        {
            Settings.LastUsedFolder = folder;
            SaveSettings();
        }
    }

    public static void AddRecent(string outputPath, string action, IEnumerable<string>? inputs = null, string result = "Success") =>
        AddRecentOutputs(new[] { outputPath }, action, inputs, result);

    public static void AddRecentOutputs(IEnumerable<string> outputPaths, string action,
        IEnumerable<string>? inputs = null, string result = "Success", string? errorMessage = null)
    {
        var outputs = outputPaths.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var primary = outputs.FirstOrDefault() ?? "";
        var date = DateTime.Now;
        var item = new RecentActivity
        {
            FileName = outputs.Count > 1 ? $"{outputs.Count} output files" : outputs.Count == 0 ? $"{action} — {result}" : Path.GetFileName(primary.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
            OutputFileName = outputs.Count > 1 ? $"{outputs.Count} output files" : outputs.Count == 0 ? $"{action} — {result}" : Path.GetFileName(primary.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
            Action = action, OperationType = action, TimeLabel = date.ToString("g"), ProcessedAt = date,
            FileLocation = primary, InputFilesJson = JsonSerializer.Serialize(inputs ?? Array.Empty<string>()),
            OutputFilesJson = JsonSerializer.Serialize(outputs), Result = result, ErrorMessage = errorMessage ?? ""
        };
        try
        {
            item.Id = Store.AddActivity(item);
            RecentItems.Insert(0, item);
            while (RecentItems.Count > 100) RecentItems.RemoveAt(RecentItems.Count - 1);
        }
        catch (Exception ex)
        {
            AppLogger.Error("Could not persist recent activity", ex, "Storage");
            // Keep the current-session activity visible, while making the persistence failure explicit.
            item.Result = result + " (history not saved)";
            RecentItems.Insert(0, item);
        }
    }

    public static void ClearHistory()
    {
        try { Store.ClearHistory(); RecentItems.Clear(); }
        catch (Exception ex) { AppLogger.Error("Could not clear activity history", ex, "Storage"); throw; }
    }

    public static void ResetSettings()
    {
        Settings = SettingsValidator.Normalize(new AppSettings());
        SaveSettings();
    }
}
