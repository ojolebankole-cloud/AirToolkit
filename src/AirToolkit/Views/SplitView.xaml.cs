using System.Windows;
using System.Windows.Controls;
using AirToolkit.ViewModels;

namespace AirToolkit.Views;

/// <summary>Presentation-only adapters for mode-specific panels and page-selection notifications.</summary>
public partial class SplitView : UserControl
{
    private SplitViewModel Vm=>(SplitViewModel)DataContext;
    public SplitView(){InitializeComponent();Loaded+=(_,_)=>{Vm.ActivityChanged+=ActivityChanged;Vm.OperationSucceeded+=OperationSucceeded;};Unloaded+=(_,_)=>{if(DataContext is SplitViewModel vm){vm.ActivityChanged-=ActivityChanged;vm.OperationSucceeded-=OperationSucceeded;}};}
    private void ActivityChanged(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.RefreshRecentActivity();
    private void OperationSucceeded(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.ShowToast("PDF split completed successfully.");
    private void Mode_SelectionChanged(object s,SelectionChangedEventArgs e)
    {
        if(SelectionPanel is null||RangesPanel is null||RunButton is null||ModeBox.SelectedIndex<0||DataContext is not SplitViewModel vm)return;
        vm.Mode=ModeBox.SelectedIndex;SelectionPanel.Visibility=vm.Mode==0?Visibility.Visible:Visibility.Collapsed;
        RangesPanel.Visibility=vm.Mode==2?Visibility.Visible:Visibility.Collapsed;
        RunButton.Content=vm.Mode==0?"Extract selected pages  →":"Create split PDFs  →";
    }
    private void PageSelectionChanged(object s,RoutedEventArgs e){if(DataContext is SplitViewModel vm)vm.SelectionChanged();}
}
