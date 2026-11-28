using System.Collections.ObjectModel;
using System.IO;
using AirToolkit.Services;

namespace AirToolkit.ViewModels;

public sealed class PackDocumentItem:ObservableObject
{
    private int _pages;
    public string Path{get;init;}="";
    public string Name=>System.IO.Path.GetFileName(Path);
    private int _order;
    public int Order{get=>_order;set=>Set(ref _order,value);}
    public int PageCount{get=>_pages;set=>Set(ref _pages,value);}
}

/// <summary>MVVM state and orchestration for Smart Pack, Compression and Page Numbering.</summary>
public sealed class AdvancedPdfToolsViewModel:ObservableObject
{
    private readonly IUserInteractionService _ui;private CancellationTokenSource? _cts;private bool _busy;
    private string _packTitle="Document Pack",_coverSubtitle="",_packOutputName="Document-Pack.pdf",_status="Choose a document tool.";
    private bool _addCover=true,_addDividers;private int _preset=1,_startNumber=1,_position=1,_alignment=1;private bool _excludeFirst;
    private string _numberFormat="{n}",_compressionInput="",_compressionOutput="",_compressionReport="",_numberInput="",_numberOutput="",_progressText="";
    private double _progress;private int _selectedToolIndex;
    public ObservableCollection<PackDocumentItem> PackDocuments{get;}=new();
    public string PackTitle{get=>_packTitle;set=>Set(ref _packTitle,value);}public string CoverSubtitle{get=>_coverSubtitle;set=>Set(ref _coverSubtitle,value);}
    public string PackOutputName{get=>_packOutputName;set=>Set(ref _packOutputName,value);}
    public bool AddCover{get=>_addCover;set=>Set(ref _addCover,value);}public bool AddDividers{get=>_addDividers;set=>Set(ref _addDividers,value);}
    public string Status{get=>_status;set=>Set(ref _status,value);}
    public int SelectedToolIndex{get=>_selectedToolIndex;set=>Set(ref _selectedToolIndex,Math.Clamp(value,0,2));}public bool IsBusy{get=>_busy;private set{if(Set(ref _busy,value)){OnPropertyChanged(nameof(CanEdit));BuildPackCommand.RaiseCanExecuteChanged();CompressCommand.RaiseCanExecuteChanged();NumberCommand.RaiseCanExecuteChanged();}}}
    public bool CanEdit=>!IsBusy;public double Progress{get=>_progress;private set=>Set(ref _progress,value);}public string ProgressText{get=>_progressText;private set=>Set(ref _progressText,value);}
    public string CompressionInput{get=>_compressionInput;set=>Set(ref _compressionInput,value);}public string CompressionOutput{get=>_compressionOutput;set=>Set(ref _compressionOutput,value);}public int PresetIndex{get=>_preset;set=>Set(ref _preset,value);}
    public string CompressionReport{get=>_compressionReport;private set=>Set(ref _compressionReport,value);}
    public string NumberInput{get=>_numberInput;set=>Set(ref _numberInput,value);}public string NumberOutput{get=>_numberOutput;set=>Set(ref _numberOutput,value);}
    public int StartNumber{get=>_startNumber;set{if(Set(ref _startNumber,value))OnPropertyChanged(nameof(NumberPreview));}}public string NumberFormat{get=>_numberFormat;set{if(Set(ref _numberFormat,value))OnPropertyChanged(nameof(NumberPreview));}}
    public int PositionIndex{get=>_position;set=>Set(ref _position,value);}public int AlignmentIndex{get=>_alignment;set=>Set(ref _alignment,value);}public bool ExcludeFirst{get=>_excludeFirst;set=>Set(ref _excludeFirst,value);}
    public string NumberPreview=>$"Preview: {(_numberFormat??"{n}").Replace("{n}",_startNumber.ToString())}  •  next: {(_numberFormat??"{n}").Replace("{n}",(_startNumber+1).ToString())}";
    public RelayCommand AddPackFilesCommand{get;}public RelayCommand<PackDocumentItem> RemovePackFileCommand{get;}public RelayCommand<PackDocumentItem> MovePackUpCommand{get;}public RelayCommand<PackDocumentItem> MovePackDownCommand{get;}public AsyncRelayCommand BuildPackCommand{get;}
    public RelayCommand BrowseCompressionCommand{get;}public RelayCommand BrowseCompressionOutputCommand{get;}public AsyncRelayCommand CompressCommand{get;}
    public RelayCommand BrowseNumberInputCommand{get;}public RelayCommand BrowseNumberOutputCommand{get;}public AsyncRelayCommand NumberCommand{get;}public RelayCommand CancelCommand{get;}
    public AdvancedPdfToolsViewModel(IUserInteractionService ui)
    {
        _ui=ui;
        AddPackFilesCommand=new(()=>AddPackFiles(),()=>!IsBusy);RemovePackFileCommand=new(RemovePackFile,_=>!IsBusy);MovePackUpCommand=new(x=>MovePack(x,-1),_=>!IsBusy);MovePackDownCommand=new(x=>MovePack(x,1),_=>!IsBusy);
        BuildPackCommand=new(async _=>await BuildPackAsync(),()=>PackDocuments.Count>0&&!IsBusy);
        BrowseCompressionCommand=new(()=>{var p=_ui.PickPdfFiles()?.FirstOrDefault();if(p!=null){CompressionInput=p;CompressionOutput=Path.Combine(Path.GetDirectoryName(p)!,Path.GetFileNameWithoutExtension(p)+"-compressed.pdf");}});
        BrowseCompressionOutputCommand=new(()=>CompressionOutput=_ui.PickSavePdf("compressed.pdf",AppSession.GetInitialOutputFolder())??CompressionOutput);
        CompressCommand=new(async _=>await CompressAsync(),()=>!IsBusy&&!string.IsNullOrWhiteSpace(CompressionInput)&&!string.IsNullOrWhiteSpace(CompressionOutput));
        BrowseNumberInputCommand=new(()=>{var p=_ui.PickPdfFiles()?.FirstOrDefault();if(p!=null){NumberInput=p;NumberOutput=Path.Combine(Path.GetDirectoryName(p)!,Path.GetFileNameWithoutExtension(p)+"-numbered.pdf");}});
        BrowseNumberOutputCommand=new(()=>NumberOutput=_ui.PickSavePdf("numbered.pdf",AppSession.GetInitialOutputFolder())??NumberOutput);
        NumberCommand=new(async _=>await NumberAsync(),()=>!IsBusy&&!string.IsNullOrWhiteSpace(NumberInput)&&!string.IsNullOrWhiteSpace(NumberOutput));
        CancelCommand=new(()=>_cts?.Cancel());PackDocuments.CollectionChanged+=(_,_)=>{RefreshOrder();BuildPackCommand.RaiseCanExecuteChanged();OnPropertyChanged(nameof(PackSummary));};
    }
    public string PackSummary=>$"{PackDocuments.Count} document(s) • {PackDocuments.Sum(x=>x.PageCount)} source page(s)";
    private void AddPackFiles()
    {
        foreach(var path in _ui.PickPdfFiles()??Array.Empty<string>())
        {
            if(PackDocuments.Any(x=>string.Equals(x.Path,path,StringComparison.OrdinalIgnoreCase)))continue;
            try{var item=new PackDocumentItem{Path=path,PageCount=PdfAdvancedService.CountPages(path)};if(item.PageCount<1)throw new InvalidDataException("PDF has no pages.");PackDocuments.Add(item);}
            catch(Exception ex){_ui.Warn($"Could not add {Path.GetFileName(path)}: {ex.Message}","Document pack");}
        }
        Status="Arrange the documents in the order you want them to appear in the final pack.";
    }
    private void RemovePackFile(PackDocumentItem? item){if(item!=null)PackDocuments.Remove(item);}
    private void MovePack(PackDocumentItem? item,int delta){if(item==null)return;var i=PackDocuments.IndexOf(item);var j=i+delta;if(j>=0&&j<PackDocuments.Count)PackDocuments.Move(i,j);RefreshOrder();}
    private void RefreshOrder(){for(var i=0;i<PackDocuments.Count;i++)PackDocuments[i].Order=i+1;}
    private async Task BuildPackAsync()
    {
        if(PackDocuments.Count==0)return;var sources=PackDocuments.Select(x=>x.Path).ToArray();var requestedName=string.IsNullOrWhiteSpace(PackOutputName)?"Document-Pack.pdf":PackOutputName.Trim();var outputName=requestedName.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)?requestedName:requestedName+".pdf";
        var output=_ui.PickSavePdf(Path.GetFileNameWithoutExtension(outputName),AppSession.GetInitialOutputFolder());if(output==null)return;
        var packTitle=PackTitle;var addCover=AddCover;var addDividers=AddDividers;var subtitle=CoverSubtitle;
        var progress=new Progress<(int done,int total,string item)>(p=>{Progress=p.total==0?100:p.done*100d/p.total;ProgressText=$"{p.done}/{p.total} pages • {p.item}";});
        await RunAsync("Creating document pack…",async token=>await Task.Run(()=>PdfAdvancedService.BuildDocumentPack(sources,output,packTitle,addCover,addDividers,subtitle,token,progress),token),"Document pack created successfully.");
    }
    private async Task CompressAsync()
    {
        if(!File.Exists(CompressionInput)){_ui.Warn("Choose an existing input PDF.");return;}if(string.IsNullOrWhiteSpace(CompressionOutput))CompressionOutput=_ui.PickSavePdf("compressed.pdf",AppSession.GetInitialOutputFolder())??"";if(string.IsNullOrWhiteSpace(CompressionOutput))return;
        await RunAsync("Rewriting PDF structure…",async token=>{var result=await Task.Run(()=>PdfAdvancedService.Compress(CompressionInput,CompressionOutput,(CompressionPreset)Math.Clamp(PresetIndex,0,2),token),token);CompressionReport=$"Original: {Format(result.OriginalBytes)}\nOutput: {Format(result.OutputBytes)}\nChange: {(result.BecameLarger?$"{Math.Abs(result.ReductionPercent):0.##}% increase":result.ReductionPercent==0?"No size change":$"{Math.Abs(result.ReductionPercent):0.##}% reduction")}\n{result.Message}";},"Compression analysis completed.");
    }
    private async Task NumberAsync()
    {
        if(!File.Exists(NumberInput)){_ui.Warn("Choose an existing input PDF.");return;}if(string.IsNullOrWhiteSpace(NumberOutput))NumberOutput=_ui.PickSavePdf("numbered.pdf",AppSession.GetInitialOutputFolder())??"";if(string.IsNullOrWhiteSpace(NumberOutput))return;
        await RunAsync("Applying page numbers…",async token=>await Task.Run(()=>PdfAdvancedService.NumberPages(NumberInput,NumberOutput,StartNumber,NumberFormat,(NumberPosition)Math.Clamp(PositionIndex,0,1),(NumberAlignment)Math.Clamp(AlignmentIndex,0,2),ExcludeFirst,token),token),"Page numbers applied successfully.");
    }
    private async Task RunAsync(string message,Func<CancellationToken,Task> action,string success)
    {
        IsBusy=true;_cts=new();Progress=0;ProgressText=message;Status=message;
        try{await action(_cts.Token);Status=success;Progress=100;}
        catch(OperationCanceledException){Status="Operation cancelled. Original documents were not modified.";}
        catch(Exception ex){Status=$"Operation failed: {ex.Message}";AppLogger.Error(message,ex,"PdfAdvanced");_ui.Warn(ex.Message,"PDF operation failed");}
        finally{_cts.Dispose();_cts=null;IsBusy=false;}
    }
    private static string Format(long bytes)=>bytes<1024?$"{bytes} B":bytes<1048576?$"{bytes/1024d:0.##} KB":$"{bytes/1048576d:0.##} MB";
}
