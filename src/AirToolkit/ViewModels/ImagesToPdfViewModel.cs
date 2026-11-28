using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media.Imaging;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

/// <summary>Owns image collection/order/rotation, export options, processing lifecycle, progress and cancellation.</summary>
public sealed class ImagesToPdfViewModel : ScreenViewModel
{
    private readonly IUserInteractionService _ui;private CancellationTokenSource? _cts;private string _status="",_lastOutput="";
    private int _pageSize,_orientation,_fit,_margin=1,_quality=1,_completed,_total;
    private bool _busy;private ImageFileItem? _selectedImage;
    public ObservableCollection<ImageFileItem> Images{get;}=new();
    public new string Status{get=>_status;private set=>Set(ref _status,value);}
    public string CountText=>$"{Images.Count} image(s)";
    public ImageFileItem? SelectedImage{get=>_selectedImage;set{if(Set(ref _selectedImage,value))OnPropertyChanged(nameof(PreviewCaption));}}
    public string PreviewCaption=>SelectedImage is null?"Add an image to preview the page layout.":$"{SelectedImage.Name} • {SelectedImage.Dimensions} • {SelectedImage.Rotation}° rotation";
    public int PageSizeIndex{get=>_pageSize;set=>Set(ref _pageSize,value);}
    public int OrientationIndex{get=>_orientation;set=>Set(ref _orientation,value);}
    public int FitIndex{get=>_fit;set=>Set(ref _fit,value);}
    public int MarginIndex{get=>_margin;set=>Set(ref _margin,value);}
    public int QualityIndex{get=>_quality;set=>Set(ref _quality,value);}
    public int Completed{get=>_completed;private set{if(Set(ref _completed,value))OnPropertyChanged(nameof(ProgressPercent));}}
    public double ProgressPercent=>Total<=0?0:Math.Min(100,Completed*100d/Total);
    public int Total{get=>_total;private set{if(Set(ref _total,value))OnPropertyChanged(nameof(ProgressPercent));}}
    public bool IsBusyWorkflow{get=>_busy;private set{if(Set(ref _busy,value)){ConvertCommand.RaiseCanExecuteChanged();ClearCommand.RaiseCanExecuteChanged();BrowseCommand.RaiseCanExecuteChanged();RemoveCommand.RaiseCanExecuteChanged();RotateCommand.RaiseCanExecuteChanged();MoveUpCommand.RaiseCanExecuteChanged();MoveDownCommand.RaiseCanExecuteChanged();OnPropertyChanged(nameof(CanConvert));}}}
    public string LastOutput=>_lastOutput;
    public bool HasOutput=>!string.IsNullOrWhiteSpace(_lastOutput);
    public bool CanConvert=>Images.Count>0&&!IsBusyWorkflow;
    public RelayCommand BrowseCommand{get;}public RelayCommand<IEnumerable<string>> AddFilesCommand{get;}
    public RelayCommand<ImageFileItem> RemoveCommand{get;}public RelayCommand<ImageFileItem> RotateCommand{get;}
    public RelayCommand<ImageFileItem> MoveUpCommand{get;}public RelayCommand<ImageFileItem> MoveDownCommand{get;}
    public RelayCommand ClearCommand{get;}public AsyncRelayCommand ConvertCommand{get;}public RelayCommand CancelCommand{get;}
    public RelayCommand OpenOutputCommand{get;}public RelayCommand OpenFolderCommand{get;}
    public event EventHandler? ActivityChanged;
    public event EventHandler? OperationSucceeded;
    public ImagesToPdfViewModel(NavigationService nav,IFileProcessingService processing,IUserInteractionService ui):base(nav,processing)
    {
        _ui=ui;
        var settings=AppSession.Settings;PageSizeIndex=settings.DefaultPageSize switch{"A3"=>1,"Letter"=>2,"OriginalImage"=>3,_=>0};
        OrientationIndex=settings.DefaultImageOrientation.Equals("Landscape",StringComparison.OrdinalIgnoreCase)?1:0;
        QualityIndex=settings.DefaultImageQuality.Equals("Standard",StringComparison.OrdinalIgnoreCase)?0:1;
        BrowseCommand=new(()=>AddImages(_ui.PickImageFiles()??Array.Empty<string>()),()=>!IsBusyWorkflow);
        AddFilesCommand=new(paths=>AddImages(paths??Array.Empty<string>()));
        RemoveCommand=new(Remove,_=>!IsBusyWorkflow);RotateCommand=new(Rotate,_=>!IsBusyWorkflow);MoveUpCommand=new(x=>Move(x,-1),_=>!IsBusyWorkflow);MoveDownCommand=new(x=>Move(x,1),_=>!IsBusyWorkflow);
        ClearCommand=new(()=>{Images.Clear();SelectedImage=null;Status="";NotifyCollection();},()=>!IsBusyWorkflow);
        ConvertCommand=new(async _=>await ConvertAsync(),()=>Images.Count>0&&!IsBusyWorkflow);
        CancelCommand=new(()=>_cts?.Cancel());
        OpenOutputCommand=new(()=>{if(File.Exists(_lastOutput))_ui.OpenFile(_lastOutput);});
        OpenFolderCommand=new(()=>{var folder=Path.GetDirectoryName(_lastOutput);if(folder is not null&&Directory.Exists(folder))_ui.RevealFile(folder);});
        Images.CollectionChanged+=(s,e)=>{NotifyCollection();ConvertCommand.RaiseCanExecuteChanged();};
    }
    public void AddImages(IEnumerable<string> paths)
    {
        if(IsBusyWorkflow)return;int added=0;
        foreach(var path in paths)
        {
            if(!File.Exists(path)||Images.Any(i=>string.Equals(i.Path,path,StringComparison.OrdinalIgnoreCase)))continue;
            try{var bmp=new BitmapImage();bmp.BeginInit();bmp.UriSource=new Uri(path);bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=180;bmp.EndInit();bmp.Freeze();Images.Add(new ImageFileItem{Path=path,Thumbnail=bmp,Dimensions=$"{bmp.PixelWidth:N0} × {bmp.PixelHeight:N0} px"});added++;}
            catch(Exception ex){AppLogger.Warning($"Skipped image {path}: {ex.Message}","FileProcessing");}
        }
        if(SelectedImage is null&&Images.Count>0)SelectedImage=Images[^1];
        if(added>0)Status=$"Added {added} image(s). Arrange the page order before exporting.";
        NotifyCollection();
    }
    private void NotifyCollection(){OnPropertyChanged(nameof(CountText));OnPropertyChanged(nameof(PreviewCaption));OnPropertyChanged(nameof(CanConvert));}
    private void Remove(ImageFileItem? item){if(item is null)return;var index=Images.IndexOf(item);Images.Remove(item);if(SelectedImage==item)SelectedImage=Images.Count==0?null:Images[Math.Clamp(index-1,0,Images.Count-1)];}
    private void Rotate(ImageFileItem? item){if(item is not null)item.Rotation=(item.Rotation+90)%360;OnPropertyChanged(nameof(PreviewCaption));}
    private void Move(ImageFileItem? item,int offset){if(item is null)return;var i=Images.IndexOf(item);var j=i+offset;if(j>=0&&j<Images.Count)Images.Move(i,j);}
    public void MoveBefore(ImageFileItem moving,ImageFileItem target){var old=Images.IndexOf(moving);var next=Images.IndexOf(target);if(old<0||next<0||old==next)return;Images.Move(old,next);}
    private async Task ConvertAsync()
    {
        if(Images.Count==0){Status="Select at least one image first.";return;}
        var output=_ui.PickSavePdf("Images-document.pdf",AppSession.GetInitialOutputFolder());if(output is null)return;
        var paths=Images.Select(i=>i.Path).ToArray();var rotations=Images.Select(i=>i.Rotation).ToArray();
        var size=PageSizeIndex switch{1=>OutputPageSize.A3,2=>OutputPageSize.Letter,3=>OutputPageSize.OriginalImage,_=>OutputPageSize.A4};
        var fit=FitIndex switch{1=>ImageFitMode.Fill,2=>ImageFitMode.OriginalProportions,_=>ImageFitMode.Fit};
        var margin=MarginIndex switch{0=>12d,2=>48d,_=>28d};var quality=QualityIndex==0?ImageQuality.Standard:ImageQuality.High;
        var options=new ImagePdfOptions(size,OrientationIndex==1,fit,margin,quality);
        _cts=new();IsBusyWorkflow=true;Completed=0;Total=1;Status="Preparing images…";
        var progress=new Progress<OperationProgress>(p=>{Completed=p.Completed;Total=Math.Max(1,p.Total);Status=$"{p.Completed} / {p.Total} • {p.CurrentItem}";});
        try{var token=_cts.Token;await Task.Run(()=>FileProcessing.ImagesToPdf(paths,output,options,rotations,progress,token),token);_lastOutput=output;AppSession.RememberOutputFolder(output);AppSession.AddRecent(output,"Images converted",paths);Status=$"PDF created successfully: {output}";ActivityChanged?.Invoke(this,EventArgs.Empty);OperationSucceeded?.Invoke(this,EventArgs.Empty);}
        catch(OperationCanceledException){AppSession.AddRecentOutputs(Array.Empty<string>(),"Images converted",paths,"Cancelled");Status="Conversion cancelled. Your original images were not modified.";ActivityChanged?.Invoke(this,EventArgs.Empty);}
        catch(Exception ex){AppLogger.Error("Image-to-PDF conversion failed",ex,"FileProcessing");AppSession.AddRecentOutputs(Array.Empty<string>(),"Images converted",paths,"Failed",ex.Message);Status=$"Could not create the PDF: {ex.Message}";ActivityChanged?.Invoke(this,EventArgs.Empty);_ui.Warn(ex.Message,"Image conversion failed");}
        finally{_cts.Dispose();_cts=null;IsBusyWorkflow=false;OnPropertyChanged(nameof(LastOutput));OnPropertyChanged(nameof(HasOutput));}
    }
}
