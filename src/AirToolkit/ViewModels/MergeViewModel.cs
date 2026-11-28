using System.Collections.ObjectModel;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

/// <summary>Owns the complete merge workflow. The view only adapts drag/drop gestures and visual effects.</summary>
public sealed class MergeViewModel : ScreenViewModel
{
    private readonly IUserInteractionService _ui;
    private CancellationTokenSource? _cts;
    private string _status="", _totalPagesText="Estimated total: 0 page(s)";
    private int _completedPages, _totalPages;
    private bool _isBusy;
    public ObservableCollection<PdfFileItem> Files { get; } = new();
    public new string Status { get=>_status; private set=>Set(ref _status,value); }
    public string TotalPagesText { get=>_totalPagesText; private set=>Set(ref _totalPagesText,value); }
    public string CountText=>$"{Files.Count} document(s)";
    public int CompletedPages { get=>_completedPages; private set { if(Set(ref _completedPages,value))OnPropertyChanged(nameof(ProgressPercent)); } }
    public int TotalPages { get=>_totalPages; private set { if(Set(ref _totalPages,value))OnPropertyChanged(nameof(ProgressPercent)); } }
    public double ProgressPercent=>TotalPages<=0?0:Math.Min(100,CompletedPages*100d/TotalPages);
    public bool IsBusyWorkflow { get=>_isBusy; private set { if(Set(ref _isBusy,value)) { MergeCommand.RaiseCanExecuteChanged(); ClearCommand.RaiseCanExecuteChanged(); BrowseCommand.RaiseCanExecuteChanged(); CancelCommand.RaiseCanExecuteChanged(); RemoveCommand.RaiseCanExecuteChanged(); MoveUpCommand.RaiseCanExecuteChanged(); MoveDownCommand.RaiseCanExecuteChanged(); OnPropertyChanged(nameof(CanMerge)); OnPropertyChanged(nameof(CanClear)); } } }
    public bool CanMerge=>Files.Count>=2 && Files.All(f=>f.PageCount.HasValue) && !IsBusyWorkflow;
    public bool CanClear=>Files.Count>0&&!IsBusyWorkflow;
    public bool CanCancel=>_cts is not null;
    public RelayCommand BrowseCommand {get;}
    public RelayCommand<PdfFileItem> RemoveCommand {get;}
    public RelayCommand<PdfFileItem> MoveUpCommand {get;}
    public RelayCommand<PdfFileItem> MoveDownCommand {get;}
    public RelayCommand ClearCommand {get;}
    public AsyncRelayCommand MergeCommand {get;}
    public RelayCommand CancelCommand {get;}
    public event EventHandler? ActivityChanged;
    public event EventHandler? OperationSucceeded;
    public MergeViewModel(NavigationService navigation,IFileProcessingService processing,IUserInteractionService ui):base(navigation,processing)
    {
        _ui=ui;
        BrowseCommand=new(()=>_ = AddFilesAsync(_ui.PickPdfFiles()??Array.Empty<string>()),()=>!IsBusyWorkflow);
        RemoveCommand=new(Remove,_=>!IsBusyWorkflow); MoveUpCommand=new(x=>Move(x,-1),_=>!IsBusyWorkflow); MoveDownCommand=new(x=>Move(x,1),_=>!IsBusyWorkflow);
        ClearCommand=new(()=>{Files.Clear(); Refresh(); Status="";},()=>!IsBusyWorkflow);
        MergeCommand=new(async _=>await MergeAsync(),()=>CanMerge);
        CancelCommand=new(()=>_cts?.Cancel(),()=>CanCancel);
        Files.CollectionChanged+=(s,e)=>{OnPropertyChanged(nameof(CountText)); Refresh();};
    }
    public async Task AddFilesAsync(IEnumerable<string> paths)
    {
        if(IsBusyWorkflow)return;
        var added=new List<PdfFileItem>();
        foreach(var path in paths.Where(p=>p.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)&&File.Exists(p)))
        {
            if(Files.Any(f=>string.Equals(f.Path,path,StringComparison.OrdinalIgnoreCase)))continue;
            var item=new PdfFileItem(path); Files.Add(item); added.Add(item);
        }
        if(added.Count==0){Refresh();return;}
        IsBusyWorkflow=true;CompletedPages=0;TotalPages=1;Status="Checking selected PDF documents…";
        try
        {
            foreach(var item in added)
            {
                try { var info=await Task.Run(()=>FileProcessing.Inspect(item.Path)); item.PageCount=info.PageCount; item.Validation="Ready to merge"; }
                catch(Exception ex){item.Validation=ex.Message;}
            }
        }
        finally{IsBusyWorkflow=false;Refresh();Status=Files.Any(f=>!f.PageCount.HasValue)?"Some PDF documents need attention before merging.":"PDF documents ready to merge."; }

    }
    public void AddDroppedFiles(IEnumerable<string> paths)=>_ = AddFilesAsync(paths);
    private void Remove(PdfFileItem? item){if(item is not null)Files.Remove(item);}
    private void Move(PdfFileItem? item,int offset){if(item is null)return;var i=Files.IndexOf(item);var j=i+offset;if(j>=0&&j<Files.Count)Files.Move(i,j);}
    public void MoveBefore(PdfFileItem moving,PdfFileItem target){var old=Files.IndexOf(moving);var next=Files.IndexOf(target);if(old<0||next<0||old==next)return;Files.Move(old,next);}
    private void Refresh()
    {
        var known=Files.Where(f=>f.PageCount.HasValue).Sum(f=>f.PageCount!.Value);
        var invalid=Files.Count(f=>f.PageCount is null&&f.Validation!="Checking PDF…");
        TotalPagesText=$"Estimated total: {known} page(s)"+(invalid>0?$" • {invalid} need attention":"");
        OnPropertyChanged(nameof(CountText));OnPropertyChanged(nameof(CanMerge));OnPropertyChanged(nameof(CanClear));MergeCommand?.RaiseCanExecuteChanged();
    }
    private async Task MergeAsync()
    {
        if(!CanMerge)return;
        var output=_ui.PickSavePdf("Merged-document.pdf",AppSession.GetInitialOutputFolder()); if(output is null)return;
        var inputs=Files.Select(f=>f.Path).ToArray();
        _cts=new CancellationTokenSource();OnPropertyChanged(nameof(CanCancel));CancelCommand.RaiseCanExecuteChanged(); IsBusyWorkflow=true; Status="Preparing documents…"; CompletedPages=0;TotalPages=1;
        var progress=new Progress<MergeProgress>(p=>{CompletedPages=p.CompletedPages;TotalPages=Math.Max(1,p.TotalPages);Status=$"Merging {p.CurrentFile} • {p.CompletedPages} of {p.TotalPages} pages";});
        try
        {
            var token=_cts.Token;
            await Task.Run(()=>FileProcessing.Merge(inputs,output,progress,token),token);
            AppSession.RememberOutputFolder(output);AppSession.AddRecent(output,"PDFs merged",inputs);
            Status=$"Completed successfully • {output}";OperationSucceeded?.Invoke(this,EventArgs.Empty);ActivityChanged?.Invoke(this,EventArgs.Empty);
            if(_ui.Confirm("Your merged PDF is ready. Open it now?","Merge complete"))_ui.OpenFile(output);
            else if(_ui.Confirm("Would you like to open the containing folder?","Open output folder"))_ui.RevealFile(output);
        }
        catch(OperationCanceledException){Status="Merge cancelled. No incomplete output was kept.";AppSession.AddRecentOutputs(Array.Empty<string>(),"PDF merge",inputs,"Cancelled");ActivityChanged?.Invoke(this,EventArgs.Empty);}
        catch(Exception ex){AppLogger.Error("PDF merge failed",ex,"FileProcessing");Status=$"Merge failed: {ex.Message}";AppSession.AddRecentOutputs(Array.Empty<string>(),"PDF merge",inputs,"Failed",ex.Message);ActivityChanged?.Invoke(this,EventArgs.Empty);_ui.Warn(ex.Message,"Merge failed");}
        finally{_cts.Dispose();_cts=null;OnPropertyChanged(nameof(CanCancel));CancelCommand.RaiseCanExecuteChanged();IsBusyWorkflow=false;Refresh();}
    }
}
