using Xunit;
using AirToolkit.Services;
using PdfSharp.Pdf;
using PdfSharp.Drawing;

namespace AirToolkit.Tests;
public sealed class Phase8To10Tests
{
    private static string TempDir(){var p=Path.Combine(Path.GetTempPath(),"AirToolkitTests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
    private static string MakePdf(string dir,string name,int pages)
    {
        var path=Path.Combine(dir,name);using var doc=new PdfDocument();
        for(var i=0;i<pages;i++){var page=doc.AddPage();using var gfx=XGraphics.FromPdfPage(page);gfx.DrawString($"Page {i+1}",new XFont("Arial",14,XFontStyleEx.Regular),XBrushes.Black,new XPoint(40,40));}
        doc.Save(path);return path;
    }
    [Fact] public void SmartPack_PreservesOrderAndAddsCoverAndDividers()
    {
        var dir=TempDir();var a=MakePdf(dir,"a.pdf",2);var b=MakePdf(dir,"b.pdf",1);var output=Path.Combine(dir,"pack.pdf");
        PdfAdvancedService.BuildDocumentPack(new[]{a,b},output,"Application Pack",true,true,"Candidate documents",CancellationToken.None);
        using var result=PdfSharp.Pdf.IO.PdfReader.Open(output,PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        Assert.Equal(6,result.PageCount);Assert.True(File.Exists(a));Assert.True(File.Exists(b));
    }
    [Theory][InlineData(CompressionPreset.HighQuality)][InlineData(CompressionPreset.Balanced)][InlineData(CompressionPreset.SmallerFile)]
    public void Compression_ProducesReadableOutputAndAccurateSizes(CompressionPreset preset)
    {
        var dir=TempDir();var input=MakePdf(dir,"source.pdf",2);var output=Path.Combine(dir,"output.pdf");
        var result=PdfAdvancedService.Compress(input,output,preset,CancellationToken.None);
        using var check=PdfSharp.Pdf.IO.PdfReader.Open(output,PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        Assert.Equal(2,check.PageCount);Assert.Equal(new FileInfo(input).Length,result.OriginalBytes);Assert.Equal(new FileInfo(output).Length,result.OutputBytes);Assert.True(File.Exists(input));
    }
    [Fact] public void Numbering_CreatesNewReadableDocumentAndKeepsOriginal()
    {
        var dir=TempDir();var input=MakePdf(dir,"source.pdf",3);var output=Path.Combine(dir,"numbered.pdf");
        PdfAdvancedService.NumberPages(input,output,7,"Page {n}",NumberPosition.Bottom,NumberAlignment.Centre,true,CancellationToken.None);
        using var result=PdfSharp.Pdf.IO.PdfReader.Open(output,PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import);
        Assert.Equal(3,result.PageCount);Assert.True(File.Exists(input));
    }
}
