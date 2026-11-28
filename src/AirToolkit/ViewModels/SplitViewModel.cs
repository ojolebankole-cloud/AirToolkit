using System.Collections.ObjectModel;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

/// <summary>Owns PDF inspection, page selection, range validation, processing, progress and cancellation.</summary>
public sealed class SplitViewModel : ScreenViewModel
{
    private readonly IUserInteractionService _ui; private CancellationTokenSource? _cts;
    private string? _input,_lastOutput; private string _outputDirectory=AppSession.GetInitialOutputFolder();
    private string _fileNameText="No PDF selected",_pageCountText="",_status="",_rangesText="1-5\n6-10";
    private int _pageCount,_mode,_completed,_total; private bool _busy,_isLoading;
    public ObservableCollection<PageTile> Pages{get;}=new();
    public string FileNameText{get=>_fileNameText;private set=>Set(ref _fileNameText,value);}
    public string PageCountText{get=>_pageCountText;private set=>Set(ref _pageCountText,value);}
    public string Status{get=>_status;private set=>Set(ref _status,value);}
    public string OutputDirectory{get=>_outputDirectory;private set=>Set(ref _outputDirectory,value);}
    public string RangesText{get=>_rangesText;set=>Set(ref _rangesText,value);}
    public int Mode{get=>_mode;set{if(Set(ref _mode,value))OnPropertyChanged(nameof(IsSelectionMode));}}
    public bool IsSelectionMode=>Mode==0;
    public bool CanRun=>!IsBusyWorkflow&&_input is not null;
    public int Completed{get=>_completed;private set{if(Set(ref _completed,value))OnPropertyChanged(nameof(ProgressPercent));}}
    public double ProgressPercent=>Total<=0?0:Math.Min(100,Completed*100d/Total);
    public int Total{get=>_total;private set{if(Set(ref _total,value))OnPropertyChanged(nameof(ProgressPercent));}}
    public bool IsBusyWorkflow{get=>_busy||_isLoading;private set{if(Set(ref _busy,value)){RunCommand.RaiseCanExecuteChanged();BrowseCommand.RaiseCanExecuteChanged();SelectAllCommand.RaiseCanExecuteChanged();ClearSelectionCommand.RaiseCanExecuteChanged();RotateCommand.RaiseCanExecuteChanged();RemoveCommand.RaiseCanExecuteChanged();MoveUpCommand.RaiseCanExecuteChanged();MoveDownCommand.RaiseCanExecuteChanged();ChooseFolderCommand.RaiseCanExecuteChanged();OnPropertyChanged(nameof(CanRun));}}}
    public int SelectedCount=>Pages.Count(p=>p.IsSelected);
    public string SelectedCountText=>$"{SelectedCount} of {Pages.Count} pages selected";
    public bool HasOutput=>!string.IsNullOrWhiteSpace(_lastOutput);
    public bool CanCancel=>_cts is not null;
    public RelayCommand BrowseCommand{get;} public RelayCommand ChooseFolderCommand{get;}
    public RelayCommand SelectAllCommand{get;} public RelayCommand ClearSelectionCommand{get;}
    public RelayCommand<PageTile> RotateCommand{get;} public RelayCommand<PageTile> RemoveCommand{get;}
    public RelayCommand<PageTile> MoveUpCommand{get;} public RelayCommand<PageTile> MoveDownCommand{get;}
    public AsyncRelayCommand RunCommand{get;}
    public RelayCommand CancelCommand{get;} public RelayCommand OpenOutputCommand{get;} public RelayCommand OpenFolderCommand{get;}
    public event EventHandler? ActivityChanged;
    public event EventHandler? OperationSucceeded;
    public SplitViewModel(NavigationService nav,IFileProcessingService processing,IUserInteractionService ui):base(nav,processing)
    {
        _ui=ui;
        BrowseCommand=new(()=>_ = LoadPdfAsync(_ui.PickPdfFiles()?.FirstOrDefault()),()=>!IsBusyWorkflow);
        LoadCommand=new(async _=>await LoadPdfAsync(_input));
        ChooseFolderCommand=new(ChooseFolder,()=>!IsBusyWorkflow);
        SelectAllCommand=new(()=>{foreach(var p in Pages)p.IsSelected=true;SelectionChanged();},()=>!IsBusyWorkflow);
        ClearSelectionCommand=new(()=>{foreach(var p in Pages)p.IsSelected=false;SelectionChanged();},()=>!IsBusyWorkflow);
        RotateCommand=new(p=>{if(p is not null)p.Rotation=(p.Rotation+90)%360;},_=>!IsBusyWorkflow);
        RemoveCommand=new(p=>{if(p is not null)p.IsSelected=false;SelectionChanged();},_=>!IsBusyWorkflow);
        MoveUpCommand=new(p=>Move(p,-1),_=>!IsBusyWorkflow);MoveDownCommand=new(p=>Move(p,1),_=>!IsBusyWorkflow);
        RunCommand=new(async _=>await RunAsync(),()=>!IsBusyWorkflow&&_input is not null);
        CancelCommand=new(()=>_cts?.Cancel(),()=>CanCancel);
        OpenOutputCommand=new(()=>{if(_lastOutput is not null&&File.Exists(_lastOutput))_ui.OpenFile(_lastOutput);});
        OpenFolderCommand=new(()=>{if(_lastOutput is null)return;var folder=Directory.Exists(_lastOutput)?_lastOutput:Path.GetDirectoryName(_lastOutput);if(folder is not null&&Directory.Exists(folder))_ui.RevealFile(folder);});
        Pages.CollectionChanged+=(s,e)=>{OnPropertyChanged(nameof(SelectedCountText));OnPropertyChanged(nameof(SelectedCount));};
    }
    public async Task LoadPdfAsync(string? path)
    {
        if(IsBusyWorkflow||string.IsNullOrWhiteSpace(path))return;
        _isLoading=true;NotifyBusyState();
        try
        {
            _lastOutput=null;OnPropertyChanged(nameof(HasOutput));
            Status="Inspecting PDF…";
            var info=await Task.Run(()=>FileProcessing.Inspect(path));
            _input=path;_pageCount=info.PageCount;Pages.Clear();OnPropertyChanged(nameof(CanRun));RunCommand.RaiseCanExecuteChanged();
            for(int i=1;i<=_pageCount;i++)Pages.Add(new PageTile{PageNumber=i});
            FileNameText=Path.GetFileName(path);PageCountText=$"{_pageCount:N0} page(s) • Ready";Status="Rendering page previews…";
            var count=Math.Min(_pageCount,160);
            try{await Task.Run(()=>FileProcessing.RenderPageThumbnails(path,count,(idx,bmp)=>System.Windows.Application.Current.Dispatcher.Invoke(()=>{if(idx<Pages.Count)Pages[idx].Thumbnail=bmp;})));}
            catch(Exception ex){Status=$"Some previews could not be rendered: {ex.Message}. Page operations remain available.";return;}
            Status=_pageCount>count?$"Previews ready for first {count} pages. Remaining pages remain selectable.":"Page previews ready. Select, reorder, rotate or deselect pages.";
            RunCommand.RaiseCanExecuteChanged();
        }
        catch(Exception ex){_input=null;Pages.Clear();FileNameText="No PDF selected";PageCountText="";OnPropertyChanged(nameof(CanRun));RunCommand.RaiseCanExecuteChanged();Status=$"Unable to read this PDF: {ex.Message}";_ui.Warn(Status,"Unable to read PDF");}
        finally{_isLoading=false;NotifyBusyState();}
    }
    private void NotifyBusyState()
    {
        OnPropertyChanged(nameof(IsBusyWorkflow));OnPropertyChanged(nameof(CanRun));
        BrowseCommand.RaiseCanExecuteChanged();RunCommand.RaiseCanExecuteChanged();
        SelectAllCommand.RaiseCanExecuteChanged();ClearSelectionCommand.RaiseCanExecuteChanged();
        RotateCommand.RaiseCanExecuteChanged();RemoveCommand.RaiseCanExecuteChanged();
        MoveUpCommand.RaiseCanExecuteChanged();MoveDownCommand.RaiseCanExecuteChanged();
        ChooseFolderCommand.RaiseCanExecuteChanged();
    }
    public void SelectionChanged(){OnPropertyChanged(nameof(SelectedCount));OnPropertyChanged(nameof(SelectedCountText));}
    private void Move(PageTile? p,int offset){if(p is null)return;var i=Pages.IndexOf(p);var j=i+offset;if(j>=0&&j<Pages.Count)Pages.Move(i,j);}
    private void ChooseFolder(){var folder=_ui.PickFolder("Choose where split PDFs will be saved",AppSession.GetInitialOutputFolder());if(folder is not null){OutputDirectory=folder;AppSession.RememberOutputFolder(folder);Status=$"Output folder: {folder}";}}
    private static List<int> ParseRange(string input,int max)
    {
        var result=new List<int>();var seen=new HashSet<int>();
        if(string.IsNullOrWhiteSpace(input))throw new FormatException("Enter at least one page number or range.");
        foreach(var raw in input.Split(',',StringSplitOptions.TrimEntries))
        {
            if(raw.Length==0)throw new FormatException("There is an empty item in the range.");
            if(raw.Contains('-')){var a=raw.Split('-',StringSplitOptions.TrimEntries);if(a.Length!=2||!int.TryParse(a[0],out var start)||!int.TryParse(a[1],out var end)||start<1||end<start||end>max)throw new FormatException($"Invalid range '{raw}'. Use pages from 1 to {max}.");for(int n=start;n<=end;n++){if(!seen.Add(n))throw new FormatException($"Page {n} is duplicated.");result.Add(n);}}
            else if(int.TryParse(raw,out var page)&&page>=1&&page<=max){if(!seen.Add(page))throw new FormatException($"Page {page} is duplicated.");result.Add(page);}
            else throw new FormatException($"Invalid page value '{raw}'.");
        }return result;
    }
    private async Task RunAsync()
    {
        if(_input is null){Status="Choose a PDF document first.";return;}
        if(Mode==0&&!Pages.Any(p=>p.IsSelected)){Status="Select at least one page.";return;}
        var ranges=new List<IReadOnlyList<int>>();
        try{if(Mode==2){foreach(var line in RangesText.Split(new[]{'\r','\n',';'},StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))ranges.Add(ParseRange(line,_pageCount));if(ranges.Count==0)throw new FormatException("Enter one range per line, such as 1-5 and 6-10.");}}
        catch(Exception ex){Status=ex.Message;return;}
        if(!Directory.Exists(OutputDirectory)){ChooseFolder();if(!Directory.Exists(OutputDirectory))return;}
        var input=_input;var mode=Mode;var outputDirectory=OutputDirectory;var selected=Pages.Where(p=>p.IsSelected).Select(p=>new PageSelection(p.PageNumber,p.Rotation)).ToList();
        var outputs=new List<string>();_cts=new();OnPropertyChanged(nameof(CanCancel));CancelCommand.RaiseCanExecuteChanged();IsBusyWorkflow=true;Completed=0;Total=1;Status="Preparing…";
        var progress=new Progress<OperationProgress>(p=>{Completed=p.Completed;Total=Math.Max(1,p.Total);Status=$"{p.Completed:N0} / {p.Total:N0} • {p.CurrentItem}";});
        try
        {
            var token=_cts.Token;
            await Task.Run(()=>{
                if(mode==0){var outPath=FileProcessing.GetNonConflictingPath(Path.Combine(outputDirectory,$"{Path.GetFileNameWithoutExtension(input)}_extracted.pdf"));FileProcessing.ExtractPages(input,outPath,selected,progress,token);outputs.Add(outPath);}
                else if(mode==1)FileProcessing.SplitEveryPage(input,outputDirectory,progress,token,outputs.Add);
                else FileProcessing.SplitByRanges(input,outputDirectory,ranges,progress,token,outputs.Add);
            },token);
            _lastOutput=outputs.FirstOrDefault()??outputDirectory;AppSession.RememberOutputFolder(outputDirectory);AppSession.AddRecentOutputs(outputs,"PDF split",new[]{input});Status="Completed successfully. Your source PDF was not modified.";ActivityChanged?.Invoke(this,EventArgs.Empty);OperationSucceeded?.Invoke(this,EventArgs.Empty);
        }
        catch(OperationCanceledException){_lastOutput=outputs.FirstOrDefault()??outputDirectory;AppSession.AddRecentOutputs(outputs,"PDF split",new[]{input},"Cancelled");Status="Operation cancelled. Completed output files, if any, were kept.";ActivityChanged?.Invoke(this,EventArgs.Empty);}
        catch(Exception ex){AppLogger.Error("PDF split failed",ex,"FileProcessing");AppSession.AddRecentOutputs(outputs,"PDF split",new[]{input},"Failed",ex.Message);Status=$"Split failed: {ex.Message}";ActivityChanged?.Invoke(this,EventArgs.Empty);_ui.Warn(ex.Message,"Split failed");}
        finally{_cts.Dispose();_cts=null;OnPropertyChanged(nameof(CanCancel));CancelCommand.RaiseCanExecuteChanged();IsBusyWorkflow=false;OnPropertyChanged(nameof(HasOutput));OnPropertyChanged(nameof(CanRun));}
    }
}
