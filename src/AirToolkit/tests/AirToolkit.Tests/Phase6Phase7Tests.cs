using AirToolkit.Models;
using AirToolkit.Services;
using AirToolkit.ViewModels;
using Xunit;
namespace AirToolkit.Tests;
public sealed class Phase6Phase7Tests
{
 [Fact]
 public void BatchJob_ExposesQueueStatusAndProgress()
 {
  var job=new BatchJob{Type="Merge PDFs",Status="Waiting"};
  var changed=new List<string>();job.PropertyChanged+=(_,e)=>changed.Add(e.PropertyName??"");
  job.Status="Processing";job.Progress=45;job.Status="Completed";
  Assert.Equal("Completed",job.Status);Assert.Equal(45,job.Progress);
  Assert.Contains(nameof(BatchJob.Status),changed);Assert.Contains(nameof(BatchJob.Progress),changed);
 }
 [Fact]
 public void Inspector_RejectsInvalidPdfWithoutChangingSourceFile()
 {
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".pdf");var bytes=System.Text.Encoding.UTF8.GetBytes("not a PDF");
  File.WriteAllBytes(path,bytes);
  try{var service=new PdfInspectorService();var ex=Assert.Throws<InvalidDataException>(()=>service.Inspect(path));Assert.Contains("could not be opened",ex.Message,StringComparison.OrdinalIgnoreCase);Assert.Equal(bytes,File.ReadAllBytes(path));}
  finally{File.Delete(path);}
 }
}
