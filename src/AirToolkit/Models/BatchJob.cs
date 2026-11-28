using AirToolkit.ViewModels;
namespace AirToolkit.Models;
public enum BatchJobStatus { Waiting, Processing, Completed, Failed, Cancelled }
public sealed class BatchJob:ObservableObject
{
 string _status="Waiting",_details="Queued",_output="";int _progress;
 public Guid Id{get;}=Guid.NewGuid(); public string Type{get;set;}="";public string InputsJson{get;set;}="[]";public string Output{get;set;}="";
 public string Status{get=>_status;set=>Set(ref _status,value);} public string Details{get=>_details;set=>Set(ref _details,value);}
 public int Progress{get=>_progress;set=>Set(ref _progress,value);} public string OutputPath{get=>_output;set=>Set(ref _output,value);}
 [System.Text.Json.Serialization.JsonIgnore] public string[] Inputs{get;set;}=Array.Empty<string>();
 [System.Text.Json.Serialization.JsonIgnore] public CancellationTokenSource? Cancellation{get;set;}
}
