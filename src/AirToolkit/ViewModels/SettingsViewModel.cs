using AirToolkit.Models;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

/// <summary>Settings screen state and user actions. Persistence and confirmation are orchestrated here.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private AppSettings _settings;
    private readonly IUserInteractionService _interaction;
    private string _outputFolder = "", _pageSize = "A4", _orientation = "Portrait", _quality = "Standard", _theme = "Light";
    private bool _remember;
    public SettingsViewModel(AppSettings settings, IUserInteractionService interaction)
    {
        _settings = settings;
        _interaction = interaction;
        RefreshFromSettings();
        BrowseFolderCommand = new(BrowseFolder);
        SaveCommand = new(Save);
        ClearHistoryCommand = new(ClearHistory);
        ResetCommand = new(Reset);
        OpenDataFolderCommand = new(() => OpenFolder(Path.GetDirectoryName(DatabaseLocation)!, "application data"));
        OpenLogFolderCommand = new(() => OpenFolder(LogDirectory, "diagnostic log"));
    }

    public event EventHandler? Saved;
    public event EventHandler? HistoryCleared;
    public event EventHandler? ResetCompleted;
    public string DefaultOutputFolder { get => _outputFolder; set { if (Set(ref _outputFolder, value)) _settings.DefaultOutputFolder = value; } }
    public bool RememberLastUsedFolder { get => _remember; set { if (Set(ref _remember, value)) _settings.RememberLastUsedFolder = value; } }
    public string DefaultPageSize { get => _pageSize; set { if (Set(ref _pageSize, value)) _settings.DefaultPageSize = value == "Original image size" ? "OriginalImage" : value; } }
    public string DefaultImageOrientation { get => _orientation; set { if (Set(ref _orientation, value)) _settings.DefaultImageOrientation = value; } }
    public string DefaultImageQuality { get => _quality; set { if (Set(ref _quality, value)) _settings.DefaultImageQuality = value; } }
    public string Theme { get => _theme; set { if (Set(ref _theme, value)) _settings.Theme = value; } }
    public RelayCommand BrowseFolderCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand ClearHistoryCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand OpenDataFolderCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }

    public string DatabaseLocation => AppSession.Store?.DatabasePath ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AirToolkit", "airtoolkit.db");
    public string DatabaseDirectory => Path.GetDirectoryName(DatabaseLocation) ?? "";
    public string HistoryStorageDescription => $"{HistoryEntryCount} saved entries (maximum 100). History stores operation names, timestamps, file names/paths, result status and error summaries—not PDF or image contents. It is stored in the local SQLite database.";
    public int HistoryEntryCount => AppSession.Store?.GetRecentActivityCount() ?? AppSession.RecentItems.Count;
    public string LogDirectory => AppLogger.LogDirectory;
    public string LogLocation => AppLogger.LogPath;
    public string LogStorageDescription => $"Local rolling diagnostic logs. Each log is limited to {AppLogger.MaximumLogFileSizeMegabytes} MB with up to {AppLogger.RetainedRotatedLogFiles} rotated files. Exception details can include local file paths; log files are not uploaded by the app.";
    public string LocalProcessingDescription => "PDF and image processing is performed by the Windows application on this device. No account, AirToolkit backend, document upload, telemetry or analytics service is configured in the application source.";
    public string PrivacyScopeDescription => "Windows may perform its own operating-system, security and update network activity. GitHub Actions uses the network to restore build dependencies and publish build artifacts; this is separate from the running desktop app.";

    public void RefreshPrivacyDetails()
    {
        OnPropertyChanged(nameof(DatabaseLocation));
        OnPropertyChanged(nameof(DatabaseDirectory));
        OnPropertyChanged(nameof(HistoryStorageDescription));
        OnPropertyChanged(nameof(HistoryEntryCount));
        OnPropertyChanged(nameof(LogDirectory));
        OnPropertyChanged(nameof(LogLocation));
        OnPropertyChanged(nameof(LogStorageDescription));
        OnPropertyChanged(nameof(LocalProcessingDescription));
        OnPropertyChanged(nameof(PrivacyScopeDescription));
    }

    public void RefreshFromSettings()
    {
        _outputFolder = _settings.DefaultOutputFolder; _remember = _settings.RememberLastUsedFolder;
        _pageSize = _settings.DefaultPageSize == "OriginalImage" ? "Original image size" : _settings.DefaultPageSize;
        _orientation = _settings.DefaultImageOrientation; _quality = _settings.DefaultImageQuality; _theme = _settings.Theme;
        OnPropertyChanged(nameof(DefaultOutputFolder)); OnPropertyChanged(nameof(RememberLastUsedFolder));
        OnPropertyChanged(nameof(DefaultPageSize)); OnPropertyChanged(nameof(DefaultImageOrientation));
        OnPropertyChanged(nameof(DefaultImageQuality)); OnPropertyChanged(nameof(Theme));
    }
    public bool Validate(out string error)
    {
        if (string.IsNullOrWhiteSpace(DefaultOutputFolder) || !Directory.Exists(DefaultOutputFolder.Trim()))
        { error = "The default output folder must exist and be accessible."; return false; }
        var normalized = SettingsValidator.Normalize(_settings);
        if (!new[] { "A4", "A3", "Letter", "OriginalImage" }.Contains(normalized.DefaultPageSize))
        { error = "Choose a supported page size."; return false; }
        if (!new[] { "Portrait", "Landscape" }.Contains(normalized.DefaultImageOrientation) || !new[] { "Standard", "High" }.Contains(normalized.DefaultImageQuality) || !new[] { "Light", "Dark", "System" }.Contains(normalized.Theme))
        { error = "One or more settings contain an unsupported value."; return false; }
        error = ""; return true;
    }
    private void BrowseFolder()
    {
        var folder = _interaction.PickFolder("Choose the default output folder", DefaultOutputFolder);
        if (folder is not null) DefaultOutputFolder = folder;
    }
    private void Save()
    {
        if (!Validate(out var error)) { _interaction.Warn(error, "Invalid settings"); return; }
        try
        {
            if (!string.Equals(_settings.DefaultOutputFolder, DefaultOutputFolder.Trim(), StringComparison.OrdinalIgnoreCase)) _settings.LastUsedFolder = "";
            _settings.DefaultOutputFolder = DefaultOutputFolder.Trim(); _settings.RememberLastUsedFolder = RememberLastUsedFolder;
            _settings.DefaultPageSize = DefaultPageSize == "Original image size" ? "OriginalImage" : DefaultPageSize;
            _settings.DefaultImageOrientation = DefaultImageOrientation; _settings.DefaultImageQuality = DefaultImageQuality; _settings.Theme = Theme;
            AppSession.SaveSettings(); ThemeService.Apply(_settings.Theme); AppLogger.Info("User preferences saved.", "Settings"); Saved?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) { AppLogger.Error("Could not save preferences", ex, "Settings"); _interaction.Warn("AirToolkit could not save these preferences. Check that the local application data folder is writable.\n\n" + ex.Message); }
    }
    private void OpenFolder(string path, string description)
    {
        try
        {
            Directory.CreateDirectory(path);
            _interaction.RevealFile(path);
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Could not open the {description} folder", ex, "Privacy");
            _interaction.Warn($"AirToolkit could not open the {description} folder.\n\n" + ex.Message);
        }
    }
    private void ClearHistory()
    {
        if (!_interaction.Confirm("Clear all locally stored activity history? This removes the history records from the local database. It does not delete generated PDFs or other documents. It is not a forensic secure-erase guarantee.", "Clear history")) return;
        try { AppSession.ClearHistory(); RefreshPrivacyDetails(); HistoryCleared?.Invoke(this, EventArgs.Empty); }
        catch (Exception ex) { AppLogger.Error("Could not clear activity history", ex, "Settings"); _interaction.Warn("AirToolkit could not clear the local history.\n\n" + ex.Message); }
    }
    private void Reset()
    {
        if (!_interaction.Confirm("Reset all preferences to their defaults? Activity history will be kept.", "Reset settings")) return;
        try { AppSession.ResetSettings(); _settings = AppSession.Settings; RefreshFromSettings(); RefreshPrivacyDetails(); ThemeService.Apply(AppSession.Settings.Theme); ResetCompleted?.Invoke(this, EventArgs.Empty); }
        catch (Exception ex) { AppLogger.Error("Could not reset preferences", ex, "Settings"); _interaction.Warn("AirToolkit could not reset preferences.\n\n" + ex.Message); }
    }
}
