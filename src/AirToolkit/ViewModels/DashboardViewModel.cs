using AirToolkit.Services;

namespace AirToolkit.ViewModels;

public sealed class DashboardViewModel : ScreenViewModel
{
    public DashboardViewModel(NavigationService navigation, IFileProcessingService fileProcessing) : base(navigation, fileProcessing) { }
}
