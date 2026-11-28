using AirToolkit.Models;using AirToolkit.Services;
namespace AirToolkit.ViewModels;
public sealed class PdfInspectorViewModel:ObservableObject
{
 readonly PdfInspectorService _inspector;readonly IUserInteractionService _ui;PdfInspectionDetails? _details;string _status="Choose a PDF to inspect.";
 public PdfInspectorViewModel(PdfInspectorService inspector,IUserInteractionService ui){_inspector=inspector;_ui=ui;BrowseCommand=new(()=>Load(_ui.PickPdfFiles()?.FirstOrDefault()));}
 public PdfInspectionDetails? Details{get=>_details;private set=>Set(ref _details,value);}
 public string Status{get=>_status;private set=>Set(ref _status,value);}
 public RelayCommand BrowseCommand{get;}
 public void Load(string? path){if(string.IsNullOrWhiteSpace(path))return;try{Details=_inspector.Inspect(path);Status=Details.Status;}catch(Exception ex){Details=null;Status=ex.Message;AppLogger.Warning("PDF inspection failed: "+ex.Message,"PdfInspector");_ui.Warn(ex.Message,"PDF inspection failed");}}
}
