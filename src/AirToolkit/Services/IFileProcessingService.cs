using System.Windows.Media.Imaging;

namespace AirToolkit.Services;

public interface IFileProcessingService
{
    PdfInspection Inspect(string file);
    string GetNonConflictingPath(string path);
    void Merge(IReadOnlyList<string> inputs, string output, IProgress<MergeProgress>? progress, CancellationToken token);
    void ExtractPages(string input, string output, IReadOnlyList<PageSelection> pages, IProgress<OperationProgress>? progress, CancellationToken token);
    void RenderPageThumbnails(string pdfPath, int maxPages, Action<int, BitmapSource> onThumbnail, int width = 190, int height = 250);
    IReadOnlyList<string> SplitEveryPage(string input, string outputDirectory, IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null);
    IReadOnlyList<string> SplitByRanges(string input, string outputDirectory, IReadOnlyList<IReadOnlyList<int>> ranges, IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null);
    void ImagesToPdf(IReadOnlyList<string> images, string output, ImagePdfOptions options, IReadOnlyList<int>? rotations, IProgress<OperationProgress>? progress, CancellationToken token);
}

public sealed class PdfFileProcessingService : IFileProcessingService
{
    public PdfInspection Inspect(string file) => PdfService.Inspect(file);
    public string GetNonConflictingPath(string path) => PdfService.GetNonConflictingPath(path);
    public void Merge(IReadOnlyList<string> inputs, string output, IProgress<MergeProgress>? progress, CancellationToken token) => PdfService.Merge(inputs, output, progress, token);
    public void ExtractPages(string input, string output, IReadOnlyList<PageSelection> pages, IProgress<OperationProgress>? progress, CancellationToken token) => PdfService.ExtractPages(input, output, pages, progress, token);
    public void RenderPageThumbnails(string pdfPath, int maxPages, Action<int, BitmapSource> onThumbnail, int width = 190, int height = 250) => PdfService.RenderPageThumbnails(pdfPath, maxPages, onThumbnail, width, height);
    public IReadOnlyList<string> SplitEveryPage(string input, string outputDirectory, IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null) => PdfService.SplitEveryPage(input, outputDirectory, progress, token, outputCreated);
    public IReadOnlyList<string> SplitByRanges(string input, string outputDirectory, IReadOnlyList<IReadOnlyList<int>> ranges, IProgress<OperationProgress>? progress, CancellationToken token, Action<string>? outputCreated = null) => PdfService.SplitByRanges(input, outputDirectory, ranges, progress, token, outputCreated);
    public void ImagesToPdf(IReadOnlyList<string> images, string output, ImagePdfOptions options, IReadOnlyList<int>? rotations, IProgress<OperationProgress>? progress, CancellationToken token) => PdfService.ImagesToPdf(images, output, options, rotations, progress, token);
}
