using AirToolkit.Models;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

/// <summary>Shell presentation state and commands. The Window code-behind is restricted to animation/layout adapters.</summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly NavigationService _navigation;
    private readonly IUserInteractionService _interaction;
    private string _searchText = string.Empty;
    public MainWindowViewModel(NavigationService navigation, IUserInteractionService interaction)
    {
        _navigation = navigation; _interaction = interaction;
        NavigateDashboardCommand = new(() => _navigation.Navigate(AppPage.Dashboard));
        NavigateMergeCommand = new(() => _navigation.Navigate(AppPage.Merge));
        NavigateSplitCommand = new(() => _navigation.Navigate(AppPage.Split));
        NavigateImagesCommand = new(() => _navigation.Navigate(AppPage.Images));
        NavigateSettingsCommand = new(() => _navigation.Navigate(AppPage.Settings));
        NavigateInspectorCommand = new(() => _navigation.Navigate(AppPage.Inspector));
        NavigateBatchCommand = new(() => _navigation.Navigate(AppPage.Batch));
        NavigateSmartPackCommand = new(() => _navigation.Navigate(AppPage.SmartPack));
        NavigateCompressionCommand = new(() => _navigation.Navigate(AppPage.Compression));
        NavigateNumberingCommand = new(() => _navigation.Navigate(AppPage.Numbering));
        OpenRecentCommand = new RelayCommand<RecentActivity>(OpenRecent);
        RevealRecentCommand = new RelayCommand<RecentActivity>(RevealRecent);
    }
    public string SearchText { get => _searchText; set => Set(ref _searchText, value); }
    public RelayCommand NavigateDashboardCommand { get; }
    public RelayCommand NavigateMergeCommand { get; }
    public RelayCommand NavigateSplitCommand { get; }
    public RelayCommand NavigateImagesCommand { get; }
    public RelayCommand NavigateSettingsCommand { get; }
    public RelayCommand NavigateInspectorCommand { get; }
    public RelayCommand NavigateBatchCommand { get; }
    public RelayCommand NavigateSmartPackCommand { get; }
    public RelayCommand NavigateCompressionCommand { get; }
    public RelayCommand NavigateNumberingCommand { get; }
    public RelayCommand<RecentActivity> OpenRecentCommand { get; }
    public RelayCommand<RecentActivity> RevealRecentCommand { get; }
    private void OpenRecent(RecentActivity? activity)
    {
        if (activity is null || string.IsNullOrWhiteSpace(activity.FileLocation)) return;
        try { if (File.Exists(activity.FileLocation)) _interaction.OpenFile(activity.FileLocation); else _interaction.RevealFile(activity.FileLocation); }
        catch (Exception ex) { AppLogger.Error("Could not open recent output", ex); }
    }
    private void RevealRecent(RecentActivity? activity)
    {
        if (activity is null || string.IsNullOrWhiteSpace(activity.FileLocation)) return;
        try { _interaction.RevealFile(activity.FileLocation); }
        catch (Exception ex) { AppLogger.Error("Could not locate recent output", ex); }
    }
}
