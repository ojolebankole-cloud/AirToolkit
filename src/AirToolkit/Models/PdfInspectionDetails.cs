namespace AirToolkit.Models;
public sealed class PdfInspectionDetails
{
 public string FileName {get;set;}=""; public string FilePath {get;set;}="";
 public string FileSize {get;set;}=""; public int PageCount {get;set;}
 public string PageDimensions {get;set;}=""; public string Orientation {get;set;}="";
 public string Author {get;set;}="Not available"; public string Title {get;set;}="Not available";
 public string Created {get;set;}="Not available"; public string Modified {get;set;}="Not available";
 public string Encryption {get;set;}="Not detected"; public string Status {get;set;}="";
 public System.Windows.Media.Imaging.BitmapSource? Preview {get;set;}
}
