using AirToolkit.Services;
using System.Windows;
using System.Windows.Controls;
using AirToolkit.ViewModels;

namespace AirToolkit.Views;

/// <summary>Only WPF drag/drop gesture translation and shell visual feedback remain in the view.</summary>
public partial class MergeView : UserControl
{
    private MergeViewModel Vm=>(MergeViewModel)DataContext;
    private Point _dragStart;private bool _isDragging;
    public MergeView()
    {
        InitializeComponent();
        Loaded+=(_,_)=>{Vm.ActivityChanged+=OnActivityChanged;Vm.OperationSucceeded+=OnSucceeded;};
        Unloaded+=(_,_)=>{if(DataContext is MergeViewModel vm){vm.ActivityChanged-=OnActivityChanged;vm.OperationSucceeded-=OnSucceeded;}};
    }
    private void OnActivityChanged(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.RefreshRecentActivity();
    private void OnSucceeded(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.ShowToast("Merged PDF created successfully.");
    private void DropArea_DragEnter(object sender,DragEventArgs e){e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;UiMotion.SetDropHighlight(DropArea,e.Effects==DragDropEffects.Copy);}
    private void DropArea_DragOver(object sender,DragEventArgs e)=>e.Handled=true;
    private void DropArea_DragLeave(object sender,DragEventArgs e)=>UiMotion.SetDropHighlight(DropArea,false);
    private void DropArea_Drop(object sender,DragEventArgs e){UiMotion.SetDropHighlight(DropArea,false);if(e.Data.GetData(DataFormats.FileDrop)is string[] paths)Vm.AddDroppedFiles(paths);}
    private void FilesList_PreviewMouseLeftButtonDown(object sender,System.Windows.Input.MouseButtonEventArgs e){_dragStart=e.GetPosition(FilesList);_isDragging=true;}
    private void FilesList_PreviewMouseMove(object sender,System.Windows.Input.MouseEventArgs e)
    {
        if(!_isDragging||e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed)return;
        var point=e.GetPosition(FilesList);if(Math.Abs(point.Y-_dragStart.Y)<8)return;
        var source=ItemsControl.ContainerFromElement(FilesList,e.OriginalSource as DependencyObject) as ListBoxItem;
        if(source?.DataContext is not PdfFileItem moving)return;
        var hit=FilesList.InputHitTest(point) as DependencyObject;var target=ItemsControl.ContainerFromElement(FilesList,hit) as ListBoxItem;
        if(target?.DataContext is PdfFileItem destination&&destination!=moving){Vm.MoveBefore(moving,destination);_dragStart=point;}
    }
    private void FilesList_PreviewMouseLeftButtonUp(object sender,System.Windows.Input.MouseButtonEventArgs e)=>_isDragging=false;
}
