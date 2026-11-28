using AirToolkit.Models;
using PdfSharp.Pdf.IO;
using Docnet.Core;
using Docnet.Core.Models;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace AirToolkit.Services;
public sealed class PdfInspectorService
{
 public PdfInspectionDetails Inspect(string path)
 {
  if(!File.Exists(path)) throw new FileNotFoundException("The selected PDF could not be found.",path);
  if(!string.Equals(Path.GetExtension(path),".pdf",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Choose a file with a .pdf extension.");
  var fi=new FileInfo(path); var result=new PdfInspectionDetails{FileName=fi.Name,FilePath=fi.FullName,FileSize=FormatSize(fi.Length)};
  try
  {
   using var doc=PdfReader.Open(path,PdfDocumentOpenMode.Import);
   result.PageCount=doc.PageCount;
   if(doc.PageCount>0){var p=doc.Pages[0];var w=p.Width.Point;var h=p.Height.Point;result.PageDimensions=$"{w:0.##} × {h:0.##} pt ({w/72:0.##} × {h/72:0.##} in)";result.Orientation=w>h?"Landscape":w<h?"Portrait":"Square";}
   result.Title=Empty(doc.Info.Title);result.Author=Empty(doc.Info.Author);
   result.Created=doc.Info.CreationDate==DateTime.MinValue?"Not available":doc.Info.CreationDate.ToString("g");
   result.Modified=doc.Info.ModificationDate==DateTime.MinValue?"Not available":doc.Info.ModificationDate.ToString("g");
   result.Encryption="No encryption detected by PDFsharp";
   result.Status=doc.PageCount>0?"PDF opened successfully":"PDF opened, but contains no pages";
  }
  catch(Exception ex){throw new InvalidDataException(IsPassword(ex)?"This PDF is encrypted or password-protected. AirToolkit cannot inspect its contents without an unlocked copy.":$"The PDF could not be opened. It may be damaged, unsupported, or password-protected. Details: {ex.Message}",ex);}
  try{using var reader=DocLib.Instance.GetDocReader(path,new PageDimensions(320,420));using var page=reader.GetPageReader(0);var w=page.GetPageWidth();var h=page.GetPageHeight();var bytes=page.GetImage();var bmp=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,bytes,w*4);bmp.Freeze();result.Preview=bmp;}catch{ /* preview is optional; document inspection remains valid */ }
  return result;
 }
 private static string Empty(string? s)=>string.IsNullOrWhiteSpace(s)?"Not available":s;
 private static bool IsPassword(Exception e)=>e.Message.Contains("password",StringComparison.OrdinalIgnoreCase)||e.Message.Contains("encrypt",StringComparison.OrdinalIgnoreCase);
 private static string FormatSize(long n)=>n<1024?$"{n} B":n<1048576?$"{n/1024d:0.##} KB":$"{n/1048576d:0.##} MB";
}
