using System.Diagnostics;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Docnet.Core;
using Docnet.Core.Models;

namespace AirToolkit.Services;

public enum OutputPageSize { A4, A3, Letter, OriginalImage }
public enum ImageFitMode { Fit, Fill, OriginalProportions }
public enum ImageQuality { Standard, High }
public sealed record PdfInspection(int PageCount, string Status);
public sealed record MergeProgress(int CompletedPages, int TotalPages, string CurrentFile);
public sealed record OperationProgress(int Completed, int Total, string CurrentItem);
public sealed record PageSelection(int PageNumber, int Rotation = 0);
public sealed record ImagePdfOptions(OutputPageSize PageSize, bool Landscape, ImageFitMode FitMode,
    double MarginPoints, ImageQuality Quality);

public static class PdfService
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

    public static PdfInspection Inspect(string file)
    {
        ValidateExistingFile(file, ".pdf");
        try
        {
            using var document = PdfReader.Open(file, PdfDocumentOpenMode.Import);
            if (document.PageCount < 1) throw new InvalidDataException("The PDF contains no pages.");
            return new PdfInspection(document.PageCount, "Ready");
        }
        catch (Exception ex) when (IsPasswordError(ex))
        { throw new InvalidDataException($"'{Path.GetFileName(file)}' is password-protected or encrypted. Remove its password protection before processing.", ex); }
        catch (Exception ex) when (ex is not InvalidDataException)
        { throw new InvalidDataException($"'{Path.GetFileName(file)}' could not be read. It may be damaged, unsupported, or use PDF features this version cannot import. Details: {ex.Message}", ex); }
    }

    public static int GetPageCount(string file) => Inspect(file).PageCount;

    public static void RenderPageThumbnails(string pdfPath, int maxPages, Action<int, BitmapSource> onThumbnail, int width = 190, int height = 250)
    {
        ValidateExistingFile(pdfPath, ".pdf");
        using var reader = DocLib.Instance.GetDocReader(pdfPath, new PageDimensions(width, height));
        var count = Math.Min(reader.GetPageCount(), Math.Max(0, maxPages));
        for (var index = 0; index < count; index++)
        {
            using var page = reader.GetPageReader(index);
            var pixelWidth = page.GetPageWidth(); var pixelHeight = page.GetPageHeight(); var pixels = page.GetImage();
            var bitmap = BitmapSource.Create(pixelWidth, pixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, pixelWidth * 4);
            bitmap.Freeze(); onThumbnail(index, bitmap);
        }
    }

    public static void Merge(IReadOnlyList<string> inputFiles, string outputFile,
        IProgress<MergeProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (inputFiles is null || inputFiles.Count < 2) throw new InvalidOperationException("Select at least two PDF files to merge.");
        var paths = inputFiles.ToArray(); ValidateOutputPath(outputFile, paths);
        var inspections = paths.Select(Inspect).ToArray(); var totalPages = inspections.Sum(x => x.PageCount); var completed = 0;
        using var output = new PdfDocument();
        for (var fileIndex = 0; fileIndex < paths.Length; fileIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var input = PdfReader.Open(paths[fileIndex], PdfDocumentOpenMode.Import);
            if (input.PageCount != inspections[fileIndex].PageCount) throw new InvalidDataException($"'{Path.GetFileName(paths[fileIndex])}' changed during preparation.");
            for (var pageIndex = 0; pageIndex < input.PageCount; pageIndex++)
            { cancellationToken.ThrowIfCancellationRequested(); output.AddPage(input.Pages[pageIndex]); progress?.Report(new MergeProgress(++completed, totalPages, Path.GetFileName(paths[fileIndex]))); }
        }
        SaveSafely(output, outputFile, cancellationToken);
    }

    public static void ExtractPages(string inputFile, string outputFile, IReadOnlyList<int> pageNumbers) =>
        ExtractPages(inputFile, outputFile, pageNumbers.Select(p => new PageSelection(p)).ToList(), null, CancellationToken.None);

    public static void ExtractPages(string inputFile, string outputFile, IReadOnlyList<PageSelection> pages,
        IProgress<OperationProgress>? progress, CancellationToken token)
    {
        ValidateExistingFile(inputFile, ".pdf"); _ = Inspect(inputFile); ValidateOutputPath(outputFile, new[] { inputFile });
        if (pages is null || pages.Count == 0) throw new InvalidOperationException("Select at least one page.");
        if (pages.Select(p => p.PageNumber).Distinct().Count() != pages.Count) throw new InvalidOperationException("A page is selected more than once.");
        using var input = PdfReader.Open(inputFile, PdfDocumentOpenMode.Import); using var output = new PdfDocument();
        for (var i = 0; i < pages.Count; i++)
        {
            token.ThrowIfCancellationRequested(); var selection = pages[i];
            if (selection.PageNumber < 1 || selection.PageNumber > input.PageCount) throw new InvalidOperationException($"Page {selection.PageNumber} is outside this document ({input.PageCount} pages).");
            var page = output.AddPage(input.Pages[selection.PageNumber - 1]);
            if (selection.Rotation % 360 != 0) page.Rotate = (page.Rotate + selection.Rotation + 360) % 360;
            progress?.Report(new OperationProgress(i + 1, pages.Count, $"Page {selection.PageNumber}"));
        }
        SaveSafely(output, outputFile, token);
    }

    public static IReadOnlyList<string> SplitEveryPage(string inputFile, string outputDirectory, IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null)
    {
        var outputs = new List<string>();
        ValidateExistingFile(inputFile, ".pdf"); _ = Inspect(inputFile); EnsureOutputDirectory(outputDirectory);
        using var input = PdfReader.Open(inputFile, PdfDocumentOpenMode.Import);
        var stem = Path.GetFileNameWithoutExtension(inputFile); var digits = Math.Max(3, input.PageCount.ToString().Length);
        for (var i = 0; i < input.PageCount; i++)
        {
            token.ThrowIfCancellationRequested(); using var output = new PdfDocument(); output.AddPage(input.Pages[i]);
            var path = GetNonConflictingPath(Path.Combine(outputDirectory, $"{stem}_page_{(i + 1).ToString().PadLeft(digits, '0')}.pdf"));
            SaveSafely(output, path, token); outputs.Add(path); outputCreated?.Invoke(path); progress?.Report(new OperationProgress(i + 1, input.PageCount, $"Page {i + 1}"));
        }
        return outputs;
    }

    // Each range is a separate output PDF. Ranges are inclusive and must not overlap.
    public static IReadOnlyList<string> SplitByRanges(string inputFile, string outputDirectory, IReadOnlyList<IReadOnlyList<int>> ranges,
        IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null)
    {
        var outputs = new List<string>();
        ValidateExistingFile(inputFile, ".pdf"); _ = Inspect(inputFile); EnsureOutputDirectory(outputDirectory);
        if (ranges is null || ranges.Count == 0) throw new InvalidOperationException("Enter at least one page range.");
        using var input = PdfReader.Open(inputFile, PdfDocumentOpenMode.Import);
        var all = ranges.SelectMany(r => r).ToList();
        if (all.Count == 0 || all.Any(p => p < 1 || p > input.PageCount)) throw new InvalidOperationException($"Ranges must contain pages from 1 to {input.PageCount}.");
        if (all.Distinct().Count() != all.Count) throw new InvalidOperationException("Page ranges overlap or contain duplicate pages.");
        var stem = Path.GetFileNameWithoutExtension(inputFile); var completed = 0; var total = ranges.Sum(r => r.Count);
        for (var r = 0; r < ranges.Count; r++)
        {
            token.ThrowIfCancellationRequested(); using var output = new PdfDocument();
            foreach (var number in ranges[r]) { token.ThrowIfCancellationRequested(); output.AddPage(input.Pages[number - 1]); progress?.Report(new OperationProgress(++completed, total, $"Range {r + 1}, page {number}")); }
            var outputPath = GetNonConflictingPath(Path.Combine(outputDirectory, $"{stem}_part_{(r + 1):D2}.pdf"));
            SaveSafely(output, outputPath, token); outputs.Add(outputPath); outputCreated?.Invoke(outputPath);
        }
        return outputs;
    }

    public static void ImagesToPdf(IReadOnlyList<string> imageFiles, string outputFile,
        ImagePdfOptions options, IReadOnlyList<int>? rotations, IProgress<OperationProgress>? progress, CancellationToken token)
    {
        if (imageFiles is null || imageFiles.Count == 0) throw new InvalidOperationException("Select at least one image.");
        if (options.MarginPoints < 0 || options.MarginPoints > 144) throw new ArgumentOutOfRangeException(nameof(options), "Margins must be between 0 and 144 points.");
        ValidateOutputPath(outputFile, imageFiles);
        foreach (var file in imageFiles) { ValidateExistingFile(file); if (!ImageExtensions.Contains(Path.GetExtension(file))) throw new InvalidDataException($"'{Path.GetFileName(file)}' is not a supported image format."); }
        var temporaryImages = new List<string>();
        try
        {
            using var document = new PdfDocument();
            for (var index = 0; index < imageFiles.Count; index++)
            {
                token.ThrowIfCancellationRequested(); var file = imageFiles[index];
                var preparedPath = options.Quality == ImageQuality.Standard ? PrepareStandardImage(file) : file;
                if (!string.Equals(preparedPath, file, StringComparison.OrdinalIgnoreCase)) temporaryImages.Add(preparedPath);
                using var image = XImage.FromFile(preparedPath); var page = document.AddPage();
                var rotation = rotations is not null && index < rotations.Count ? ((rotations[index] % 360) + 360) % 360 : 0;
                var quarterTurn = rotation % 180 != 0;
                var rotatedWidth = quarterTurn ? image.PixelHeight : image.PixelWidth;
                var rotatedHeight = quarterTurn ? image.PixelWidth : image.PixelHeight;
                if (options.PageSize == OutputPageSize.OriginalImage)
                { page.Width = XUnit.FromPoint(Math.Max(1, rotatedWidth) * 72d / 96d); page.Height = XUnit.FromPoint(Math.Max(1, rotatedHeight) * 72d / 96d); }
                else
                {
                    page.Size = options.PageSize switch { OutputPageSize.A3 => PdfSharp.PageSize.A3, OutputPageSize.Letter => PdfSharp.PageSize.Letter, _ => PdfSharp.PageSize.A4 };
                    page.Orientation = options.Landscape ? PdfSharp.PageOrientation.Landscape : PdfSharp.PageOrientation.Portrait;
                }
                using var gfx = XGraphics.FromPdfPage(page);
                var available = new XRect(options.MarginPoints, options.MarginPoints,
                    Math.Max(1, page.Width.Point - options.MarginPoints * 2), Math.Max(1, page.Height.Point - options.MarginPoints * 2));
                var sx = available.Width / rotatedWidth; var sy = available.Height / rotatedHeight;
                var scale = options.FitMode switch { ImageFitMode.Fill => Math.Max(sx, sy), ImageFitMode.OriginalProportions => 1d, _ => Math.Min(sx, sy) };
                var drawW = image.PixelWidth * scale; var drawH = image.PixelHeight * scale;
                var dest = new XRect((page.Width.Point - drawW) / 2, (page.Height.Point - drawH) / 2, drawW, drawH);
                if (options.FitMode == ImageFitMode.Fill) gfx.IntersectClip(available);
                if (rotation != 0)
                {
                    var state = gfx.Save(); gfx.RotateAtTransform(rotation, new XPoint(dest.X + dest.Width / 2, dest.Y + dest.Height / 2));
                    gfx.DrawImage(image, dest); gfx.Restore(state);
                }
                else gfx.DrawImage(image, dest);
                progress?.Report(new OperationProgress(index + 1, imageFiles.Count, Path.GetFileName(file)));
            }
            SaveSafely(document, outputFile, token);
        }
        finally { foreach (var temp in temporaryImages) try { if (File.Exists(temp)) File.Delete(temp); } catch { } }
    }

    private static string PrepareStandardImage(string sourcePath)
    {
        // Standard mode downsamples oversized raster images to a 2200px long edge.
        // PNG is re-encoded as PNG so transparent pixels remain transparent.
        var decoder = BitmapDecoder.Create(new Uri(sourcePath), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0]; var longest = Math.Max(frame.PixelWidth, frame.PixelHeight);
        if (longest <= 2200) return sourcePath;
        var factor = 2200d / longest;
        var resized = new TransformedBitmap(frame, new ScaleTransform(factor, factor));
        var isPng = string.Equals(Path.GetExtension(sourcePath), ".png", StringComparison.OrdinalIgnoreCase);
        var temp = Path.Combine(Path.GetTempPath(), $"airtoolkit-{Guid.NewGuid():N}.{(isPng ? "png" : "jpg")}");
        try
        {
            using var stream = File.Create(temp);
            BitmapEncoder encoder;
            if (isPng) encoder = new PngBitmapEncoder();
            else encoder = new JpegBitmapEncoder { QualityLevel = 85 };
            encoder.Frames.Add(BitmapFrame.Create(resized)); encoder.Save(stream); return temp;
        }
        catch { try { if (File.Exists(temp)) File.Delete(temp); } catch { } throw; }
    }

    public static void ImagesToPdf(IReadOnlyList<string> files, string output, ImagePdfOptions options,
        IProgress<OperationProgress>? progress, CancellationToken token) =>
        ImagesToPdf(files, output, options, null, progress, token);

    // Compatibility overload retained for earlier views/callers.
    public static void ImagesToPdf(IReadOnlyList<string> files, string output, bool landscape, OutputPageSize size = OutputPageSize.A4, double marginPoints = 28) =>
        ImagesToPdf(files, output, new ImagePdfOptions(size, landscape, ImageFitMode.Fit, marginPoints, ImageQuality.High), null, null, CancellationToken.None);

    public static string GetNonConflictingPath(string path)
    {
        if (!File.Exists(path)) return path;
        var directory = Path.GetDirectoryName(path)!; var name = Path.GetFileNameWithoutExtension(path); var extension = Path.GetExtension(path);
        for (var suffix = 2; suffix < 100000; suffix++)
        { var candidate = Path.Combine(directory, $"{name} ({suffix}){extension}"); if (!File.Exists(candidate)) return candidate; }
        throw new IOException("Could not find an unused output filename.");
    }

    private static bool IsPasswordError(Exception ex)
    { var text = (ex.Message + " " + ex.GetType().Name).ToLowerInvariant(); return text.Contains("password") || text.Contains("encrypt") || text.Contains("security handler"); }
    private static void ValidateExistingFile(string file, params string[] extensions)
    {
        if (string.IsNullOrWhiteSpace(file)) throw new ArgumentException("A file path is required.");
        if (!File.Exists(file)) throw new FileNotFoundException("The selected file could not be found.", file);
        if (extensions.Length > 0 && !extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) throw new InvalidDataException($"'{Path.GetFileName(file)}' has an unsupported file extension.");
        if (new FileInfo(file).Length == 0) throw new InvalidDataException($"'{Path.GetFileName(file)}' is empty.");
    }
    private static void EnsureOutputDirectory(string directory)
    { if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Choose an output folder."); Directory.CreateDirectory(directory); }
    private static void ValidateOutputPath(string outputFile, IEnumerable<string> sources)
    {
        if (string.IsNullOrWhiteSpace(outputFile)) throw new ArgumentException("Choose an output file path.");
        if (!string.Equals(Path.GetExtension(outputFile), ".pdf", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The output file must use the .pdf extension.");
        var full = Path.GetFullPath(outputFile);
        if (sources.Any(s => string.Equals(Path.GetFullPath(s), full, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Choose a different output file. AirToolkit will not overwrite a source file.");
        var dir = Path.GetDirectoryName(full); if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) throw new DirectoryNotFoundException("The output folder does not exist.");
    }
    private static void SaveSafely(PdfDocument document, string outputFile, CancellationToken token = default)
    {
        var full = Path.GetFullPath(outputFile); var dir = Path.GetDirectoryName(full)!;
        var temp = Path.Combine(dir, $".{Path.GetFileNameWithoutExtension(full)}.{Guid.NewGuid():N}.tmp.pdf");
        try { token.ThrowIfCancellationRequested(); document.Save(temp); token.ThrowIfCancellationRequested(); if (File.Exists(full)) File.Replace(temp, full, null); else File.Move(temp, full); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
