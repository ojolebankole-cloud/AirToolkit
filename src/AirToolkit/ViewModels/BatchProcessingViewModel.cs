using System.Collections.ObjectModel;using System.Text.Json;using AirToolkit.Models;using AirToolkit.Services;
namespace AirToolkit.ViewModels;
public sealed class BatchProcessingViewModel:ObservableObject
{
 readonly IFileProcessingService _pdf;readonly IUserInteractionService _ui;CancellationTokenSource? _runCts;bool _running;string _status="Add processing jobs to build your queue.";
 public BatchProcessingViewModel(IFileProcessingService pdf,IUserInteractionService ui){_pdf=pdf;_ui=ui;
 AddMergeCommand=new(AddMerge);AddSplitCommand=new(AddSplit);AddImagesCommand=new(AddImages);RunCommand=new(async _=>await RunAsync(),()=>!IsRunning&&Jobs.Any(j=>j.Status=="Waiting"));
 CancelCommand=new(()=>_runCts?.Cancel(),()=>IsRunning);RemoveCommand=new((BatchJob? j)=>{if(j is not null&&j.Status!="Processing")Jobs.Remove(j);});
 RetryCommand=new((BatchJob? j)=>{if(j is not null&&j.Status=="Failed"){j.Status="Waiting";j.Details="Ready to retry";Refresh();}});
 OpenOutputCommand=new((BatchJob? j)=>{if(j is not null&&!string.IsNullOrWhiteSpace(j.OutputPath))_ui.OpenFile(j.OutputPath);});
 Jobs.CollectionChanged+=(s,e)=>Refresh();
 }
 public ObservableCollection<BatchJob> Jobs{get;}=new();public bool IsRunning{get=>_running;private set{if(Set(ref _running,value)){RunCommand.RaiseCanExecuteChanged();CancelCommand.RaiseCanExecuteChanged();}}}
 public string Status{get=>_status;private set=>Set(ref _status,value);}
 public RelayCommand AddMergeCommand{get;}public RelayCommand AddSplitCommand{get;}public RelayCommand AddImagesCommand{get;}public AsyncRelayCommand RunCommand{get;}public RelayCommand CancelCommand{get;}
 public RelayCommand<BatchJob> RemoveCommand{get;}public RelayCommand<BatchJob> RetryCommand{get;}public RelayCommand<BatchJob> OpenOutputCommand{get;}
 void AddMerge(){var files=_ui.PickPdfFiles();if(files is null||files.Count<2){_ui.Warn("Select at least two PDF files for a merge job.");return;}var output=_ui.PickSavePdf("Batch-merged.pdf",AppSession.GetInitialOutputFolder());if(output is null)return;Enqueue("Merge PDFs",files,output);}
 void AddSplit(){var files=_ui.PickPdfFiles();if(files is null||files.Count==0)return;var folder=_ui.PickFolder("Choose split output folder",AppSession.GetInitialOutputFolder());if(folder is null)return;Enqueue("Split PDF (every page)",new[]{files[0]},folder);}
 void AddImages(){var files=_ui.PickImageFiles();if(files is null||files.Count==0)return;var output=_ui.PickSavePdf("Batch-images.pdf",AppSession.GetInitialOutputFolder());if(output is null)return;Enqueue("Images to PDF",files,output);}
 void Enqueue(string type,IReadOnlyList<string> inputs,string output){if(inputs.Any(p=>!File.Exists(p))){_ui.Warn("One or more selected input files no longer exist.");return;}Jobs.Add(new BatchJob{Type=type,Inputs=inputs.ToArray(),InputsJson=JsonSerializer.Serialize(inputs),Output=output,Details="Waiting to process"});Status=$"{Jobs.Count} job(s) in queue.";Refresh();}
 void Refresh(){OnPropertyChanged(nameof(WaitingCount));OnPropertyChanged(nameof(CompletedCount));OnPropertyChanged(nameof(FailedCount));RunCommand?.RaiseCanExecuteChanged();}
 public int WaitingCount=>Jobs.Count(j=>j.Status=="Waiting");public int CompletedCount=>Jobs.Count(j=>j.Status=="Completed");public int FailedCount=>Jobs.Count(j=>j.Status=="Failed");
 async Task RunAsync(){if(IsRunning)return;IsRunning=true;_runCts=new();try{foreach(var job in Jobs.Where(j=>j.Status=="Waiting").ToArray()){_runCts.Token.ThrowIfCancellationRequested();await Execute(job,_runCts.Token);}}catch(OperationCanceledException){Status="Queue cancelled. Remaining jobs are still waiting.";}finally{_runCts.Dispose();_runCts=null;IsRunning=false;Refresh();}}
 async Task Execute(BatchJob job,CancellationToken token){job.Status="Processing";job.Details="Processing…";job.Progress=0;job.Cancellation=CancellationTokenSource.CreateLinkedTokenSource(token);Refresh();var progress=new Progress<OperationProgress>(p=>{job.Progress=p.Total<=0?0:(int)(p.Completed*100d/p.Total);job.Details=p.CurrentItem;});var mergeProgress=new Progress<MergeProgress>(p=>{job.Progress=p.TotalPages<=0?0:(int)(p.CompletedPages*100d/p.TotalPages);job.Details=$"Merging {p.CurrentFile}: {p.CompletedPages}/{p.TotalPages} pages";});
 try{await Task.Run(()=>{var ct=job.Cancellation.Token;if(job.Type=="Merge PDFs"){_pdf.Merge(job.Inputs,job.Output,mergeProgress,ct);job.OutputPath=job.Output;}else if(job.Type.StartsWith("Split")){var outputs=_pdf.SplitEveryPage(job.Inputs[0],job.Output,progress,ct);job.OutputPath=outputs.FirstOrDefault()??job.Output;}else{var opts=new ImagePdfOptions(OutputPageSize.A4,false,ImageFitMode.Fit,24,ImageQuality.Standard);_pdf.ImagesToPdf(job.Inputs,job.Output,opts,null,progress,ct);job.OutputPath=job.Output;}},job.Cancellation.Token);job.Progress=100;job.Status="Completed";job.Details="Completed successfully";AppSession.AddRecent(job.OutputPath,job.Type,job.Inputs); }
 catch(OperationCanceledException){job.Status="Cancelled";job.Details="Cancelled by user";}catch(Exception ex){job.Status="Failed";job.Details=ex.Message;AppLogger.Error($"Batch job {job.Type} failed",ex,"BatchProcessing");}finally{job.Cancellation.Dispose();job.Cancellation=null;Refresh();}}
}
