using System.IO;
using System.Windows.Controls;
using AirToolkit.Services;
using AirToolkit.ViewModels;

namespace AirToolkit.Views;

/// <summary>Thin WPF view adapter: initializes presentation-only diagnostics and forwards VM events to shell feedback.</summary>
public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        var viewModel = AppServices.Get<SettingsViewModel>();
        DataContext = viewModel;
        viewModel.Saved += (_, _) => (System.Windows.Window.GetWindow(this) as MainWindow)?.ShowToast("Preferences saved on this device.");
        viewModel.HistoryCleared += (_, _) => { (System.Windows.Window.GetWindow(this) as MainWindow)?.RefreshRecentActivity(); (System.Windows.Window.GetWindow(this) as MainWindow)?.ShowToast("Activity history cleared."); };
        viewModel.ResetCompleted += (_, _) => (System.Windows.Window.GetWindow(this) as MainWindow)?.ShowToast("Preferences restored to defaults.");
    }
}
