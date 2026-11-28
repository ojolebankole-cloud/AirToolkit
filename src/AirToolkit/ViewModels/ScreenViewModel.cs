using AirToolkit.Services;

namespace AirToolkit.ViewModels;

public abstract class ScreenViewModel : ObservableObject
{
    private bool _isBusy;
    private string _status = "";
    protected readonly NavigationService Navigation;
    public IFileProcessingService FileProcessing { get; }

    protected ScreenViewModel(NavigationService navigation, IFileProcessingService fileProcessing)
    {
        Navigation = navigation;
        FileProcessing = fileProcessing;
        GoDashboardCommand = new(() => Navigation.Navigate(AppPage.Dashboard));
        GoMergeCommand = new(() => Navigation.Navigate(AppPage.Merge));
        GoSplitCommand = new(() => Navigation.Navigate(AppPage.Split));
        GoImagesCommand = new(() => Navigation.Navigate(AppPage.Images));
        GoSettingsCommand = new(() => Navigation.Navigate(AppPage.Settings));
    }

    public bool IsBusy { get => _isBusy; set => Set(ref _isBusy, value); }
    public string Status { get => _status; set => Set(ref _status, value); }

    public RelayCommand GoDashboardCommand { get; }
    public RelayCommand GoMergeCommand { get; }
    public RelayCommand GoSplitCommand { get; }
    public RelayCommand GoImagesCommand { get; }
    public RelayCommand GoSettingsCommand { get; }
}
