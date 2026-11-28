using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace AirToolkit.Services;

public enum CompressionPreset { HighQuality, Balanced, SmallerFile }
public enum NumberPosition { Top, Bottom }
public enum NumberAlignment { Left, Centre, Right }
public sealed record CompressionResult(string OutputPath, long OriginalBytes, long OutputBytes, double ReductionPercent, bool BecameLarger, string Message);

/// <summary>Advanced PDF operations. Every operation writes to a new path and never edits source files.</summary>
public static class PdfAdvancedService
{
    public static int CountPages(string path) { using var d=PdfReader.Open(path,PdfDocumentOpenMode.Import); return d.PageCount; }

    public static void BuildDocumentPack(IReadOnlyList<string> sources,string output,string title,bool addCover,
        bool addDividers,string? coverSubtitle,CancellationToken token,IProgress<(int done,int total,string item)>? progress=null)
    {
        if(sources.Count==0) throw new InvalidOperationException("Add at least one PDF to the document pack.");
        ValidateOutput(output,sources);
        var docs=sources.Select(p=>{if(!File.Exists(p))throw new FileNotFoundException("A source PDF is missing.",p);return p;}).ToArray();
        using var result=new PdfDocument();
        if(addCover){token.ThrowIfCancellationRequested();AddTitlePage(result,string.IsNullOrWhiteSpace(title)?"Document Pack":title,coverSubtitle??"",false);}
        var total=docs.Sum(CountPages);var done=0;
        for(var i=0;i<docs.Length;i++)
        {
            token.ThrowIfCancellationRequested();
            if(addDividers) AddTitlePage(result,Path.GetFileNameWithoutExtension(docs[i]),$"Document {i+1} of {docs.Length}",true);
            using var input=PdfReader.Open(docs[i],PdfDocumentOpenMode.Import);
            foreach(PdfPage page in input.Pages){token.ThrowIfCancellationRequested();result.AddPage(page);progress?.Report((++done,total,Path.GetFileName(docs[i])));}
        }
        SaveAtomic(result,output,token);
    }

    private static void AddTitlePage(PdfDocument doc,string heading,string subtitle,bool divider)
    {
        var page=doc.AddPage();page.Size=PdfSharp.PageSize.A4;page.Orientation=PdfSharp.PageOrientation.Portrait;
        using var gfx=XGraphics.FromPdfPage(page);
        var width=page.Width.Point;var height=page.Height.Point;
        var titleFont=new XFont("Arial",divider?25:30,XFontStyleEx.Bold);
        var subFont=new XFont("Arial",13,XFontStyleEx.Regular);
        gfx.DrawString(divider?"DOCUMENT SECTION":"DOCUMENT PACK",new XFont("Arial",10,XFontStyleEx.Bold),XBrushes.SteelBlue,new XRect(60,height*.35,width-120,24),XStringFormats.Center);
        gfx.DrawString(heading,titleFont,XBrushes.DarkSlateGray,new XRect(55,height*.42,width-110,100),XStringFormats.Center);
        if(!string.IsNullOrWhiteSpace(subtitle))gfx.DrawString(subtitle,subFont,XBrushes.Gray,new XRect(65,height*.56,width-130,60),XStringFormats.Center);
        gfx.DrawLine(new XPen(XColors.LightSteelBlue,1),70,height*.64,width-70,height*.64);
    }

    public static CompressionResult Compress(string input,string output,CompressionPreset preset,CancellationToken token)
    {
        if(!File.Exists(input))throw new FileNotFoundException("Choose an existing PDF.",input);
        ValidateOutput(output,new[]{input});
        var original=new FileInfo(input).Length;
        using(var doc=PdfReader.Open(input,PdfDocumentOpenMode.Import))
        {
            token.ThrowIfCancellationRequested();
            // PDFsharp safely rewrites the PDF object structure and content streams. It does not
            // downsample embedded images; therefore no guaranteed size reduction is claimed.
            doc.Options.CompressContentStreams = true;
            doc.Options.FlateEncodeMode = preset switch
            {
                CompressionPreset.HighQuality => PdfFlateEncodeMode.BestSpeed,
                CompressionPreset.Balanced => PdfFlateEncodeMode.Default,
                _ => PdfFlateEncodeMode.BestCompression
            };
            doc.Options.UseFlateDecoderForJpegImages = preset == CompressionPreset.SmallerFile
                ? PdfUseFlateDecoderForJpegImages.Automatic
                : PdfUseFlateDecoderForJpegImages.Never;
            doc.Options.EnableCcittCompressionForBilevelImages = preset == CompressionPreset.SmallerFile;
            SaveAtomic(doc,output,token);
        }
        var size=new FileInfo(output).Length;var reduction=original==0?0:(original-size)*100d/original;
        var larger=size>original;
        var message=larger?$"The rewritten PDF is {Math.Abs(reduction):0.##}% larger than the original. The original was left untouched; use the original if file size is your priority.":
            size==original?"The rewritten PDF is the same size as the original. No size reduction was achieved.":
            $"The PDF was reduced by {reduction:0.##}%. Embedded images were not downsampled, so results depend on the source PDF.";
        return new(output,original,size,reduction,larger,$"{preset}: {message}");
    }

    public static void NumberPages(string input,string output,int startAt,string format,NumberPosition position,NumberAlignment alignment,bool excludeFirst,CancellationToken token)
    {
        if(!File.Exists(input))throw new FileNotFoundException("Choose an existing PDF.",input);
        if(startAt<0)throw new ArgumentOutOfRangeException(nameof(startAt),"Starting page number cannot be negative.");
        if(string.IsNullOrWhiteSpace(format))format="{n}";
        if(!format.Contains("{n}",StringComparison.Ordinal))throw new InvalidOperationException("The numbering format must contain {n}, for example Page {n}.");
        ValidateOutput(output,new[]{input});
        using var doc=PdfReader.Open(input,PdfDocumentOpenMode.Modify);
        for(var i=0;i<doc.PageCount;i++)
        {
            token.ThrowIfCancellationRequested();if(excludeFirst&&i==0)continue;
            var page=doc.Pages[i];var displayNumber = startAt + (excludeFirst ? i - 1 : i);
            var label=format.Replace("{n}",displayNumber.ToString(),StringComparison.Ordinal);
            using var gfx=XGraphics.FromPdfPage(page,XGraphicsPdfPageOptions.Append);
            var font=new XFont("Arial",10,XFontStyleEx.Regular);var margin=28d;
            var y=position==NumberPosition.Top?margin:page.Height.Point-margin-14;
            var rect=new XRect(margin,y,page.Width.Point-margin*2,14);
            var align=alignment switch{NumberAlignment.Left=>XStringFormats.TopLeft,NumberAlignment.Right=>XStringFormats.TopRight,_=>XStringFormats.TopCenter};
            gfx.DrawString(label,font,XBrushes.Black,rect,align);
        }
        SaveAtomic(doc,output,token);
    }

    private static void ValidateOutput(string output,IEnumerable<string> sources)
    {
        if(string.IsNullOrWhiteSpace(output)||!string.Equals(Path.GetExtension(output),".pdf",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Choose an output filename ending in .pdf.");
        var full=Path.GetFullPath(output);var dir=Path.GetDirectoryName(full);
        if(string.IsNullOrEmpty(dir)||!Directory.Exists(dir))throw new DirectoryNotFoundException("The output folder does not exist.");
        if(sources.Any(p=>string.Equals(Path.GetFullPath(p),full,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("Choose a new output filename. Original documents are never overwritten.");
    }
    private static void SaveAtomic(PdfDocument doc,string output,CancellationToken token)
    {
        var full=Path.GetFullPath(output);var temp=Path.Combine(Path.GetDirectoryName(full)!,"."+Guid.NewGuid().ToString("N")+".tmp.pdf");
        try{token.ThrowIfCancellationRequested();doc.Save(temp);token.ThrowIfCancellationRequested();if(File.Exists(full))File.Replace(temp,full,null);else File.Move(temp,full);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
