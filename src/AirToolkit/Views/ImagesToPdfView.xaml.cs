using AirToolkit.Services;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AirToolkit.ViewModels;

namespace AirToolkit.Views;

/// <summary>Only WPF-specific drag/drop and visual preview adapters remain in the view.</summary>
public partial class ImagesToPdfView : UserControl
{
    private Point _dragStart;
    private ImageFileItem? _observedImage;
    public ImagesToPdfView()
    {
        InitializeComponent();
        Loaded+=(_,_)=>{if(DataContext is ImagesToPdfViewModel vm){vm.ActivityChanged+=ActivityChanged;vm.OperationSucceeded+=OperationSucceeded;}};
        Unloaded+=(_,_)=>{if(DataContext is ImagesToPdfViewModel vm){vm.ActivityChanged-=ActivityChanged;vm.OperationSucceeded-=OperationSucceeded;}if(_observedImage is not null)_observedImage.PropertyChanged-=SelectedImageChanged;_observedImage=null;};
    }
    private void ActivityChanged(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.RefreshRecentActivity();
    private void OperationSucceeded(object? s,EventArgs e)=>(Window.GetWindow(this) as MainWindow)?.ShowToast("Image PDF created successfully.");
    private void Drop_DragEnter(object s,DragEventArgs e){e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;UiMotion.SetDropHighlight((Border)s,e.Effects==DragDropEffects.Copy);}
    private void Drop_DragOver(object s,DragEventArgs e)=>e.Handled=true;
    private void Drop_DragLeave(object s,DragEventArgs e)=>UiMotion.SetDropHighlight((Border)s,false);
    private void Drop_Drop(object s,DragEventArgs e){UiMotion.SetDropHighlight((Border)s,false);if(e.Data.GetData(DataFormats.FileDrop)is string[] paths&&(DataContext is ImagesToPdfViewModel vm))vm.AddImages(paths);}
    private void ImagesList_SelectionChanged(object s,SelectionChangedEventArgs e)
    {
        if(DataContext is not ImagesToPdfViewModel vm)return;
        if(_observedImage is not null)_observedImage.PropertyChanged-=SelectedImageChanged;
        _observedImage=ImagesList.SelectedItem as ImageFileItem;
        if(_observedImage is not null)_observedImage.PropertyChanged+=SelectedImageChanged;
        vm.SelectedImage=_observedImage;UpdatePreview();
    }
    private void SelectedImageChanged(object? sender,PropertyChangedEventArgs e)=>UpdatePreview();
    private void PreviewSettings_Changed(object s,SelectionChangedEventArgs e)
    {
        if(DataContext is not ImagesToPdfViewModel vm||PageSizeBox is null)return;
        vm.PageSizeIndex=PageSizeBox.SelectedIndex;vm.OrientationIndex=OrientationBox.SelectedIndex;
        vm.FitIndex=FitBox.SelectedIndex;vm.MarginIndex=MarginBox.SelectedIndex;vm.QualityIndex=QualityBox.SelectedIndex;UpdatePreview();
    }
    private void UpdatePreview()
    {
        if(DataContext is not ImagesToPdfViewModel vm||PreviewImage is null||PreviewPaper is null||vm.SelectedImage is not ImageFileItem item)return;
        var landscape=OrientationBox.SelectedIndex==1;
        double ratio=PageSizeBox.SelectedIndex switch{1=>0.707,2=>0.773,3=>item.Thumbnail is null?0.707:(double)item.Thumbnail.PixelWidth/item.Thumbnail.PixelHeight,_=>0.707};
        if(item.Rotation%180!=0)ratio=1/ratio;if(landscape&&PageSizeBox.SelectedIndex!=3)ratio=1/ratio;
        PreviewPaper.Width=ratio>=1?154:112;PreviewPaper.Height=ratio>=1?112:154;
        PreviewImage.Stretch=FitBox.SelectedIndex switch{1=>Stretch.UniformToFill,2=>Stretch.None,_=>Stretch.Uniform};
        PreviewImage.Margin=new Thickness(MarginBox.SelectedIndex switch{0=>4d,2=>13d,_=>8d});
        PreviewCaption.Text=vm.PreviewCaption;
    }
    private void ImagesList_PreviewMouseLeftButtonDown(object s,MouseButtonEventArgs e)=>_dragStart=e.GetPosition(null);
    private void ImagesList_PreviewMouseMove(object s,MouseEventArgs e)
    {
        if(e.LeftButton!=MouseButtonState.Pressed)return;var p=e.GetPosition(null);
        if(Math.Abs(p.X-_dragStart.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(p.Y-_dragStart.Y)<SystemParameters.MinimumVerticalDragDistance)return;
        if(ImagesList.SelectedItem is ImageFileItem item)DragDrop.DoDragDrop(ImagesList,item,DragDropEffects.Move);
    }
    private void ImagesList_DragOver(object s,DragEventArgs e)=>e.Effects=e.Data.GetDataPresent(typeof(ImageFileItem))?DragDropEffects.Move:DragDropEffects.None;
    private void ImagesList_Drop(object s,DragEventArgs e)
    {
        if(e.Data.GetData(typeof(ImageFileItem)) is not ImageFileItem dragged||DataContext is not ImagesToPdfViewModel vm)return;
        var target=ItemsControl.ContainerFromElement(ImagesList,e.OriginalSource as DependencyObject) as ListBoxItem;
        if(target?.DataContext is ImageFileItem destination&&destination!=dragged)vm.MoveBefore(dragged,destination);
    }
}
