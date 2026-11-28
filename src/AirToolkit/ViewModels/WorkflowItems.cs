using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace AirToolkit.ViewModels;

public abstract class WorkflowItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}
public sealed class PdfFileItem : WorkflowItem
{
    private int? _pageCount; private string _validation = "Checking PDF…";
    public string Path { get; }
    public string Name => System.IO.Path.GetFileName(Path);
    public string SizeLabel { get; }
    public int? PageCount { get => _pageCount; set { _pageCount=value; Changed(); Changed(nameof(PageCountLabel)); } }
    public string PageCountLabel => PageCount is int n ? $"{n} page(s)" : "Page count unavailable";
    public string Validation { get=>_validation; set { _validation=value; Changed(); } }
    public PdfFileItem(string path) { Path=path; try { var b=new FileInfo(path).Length; SizeLabel=b>=1048576?$"{b/1048576d:0.##} MB":$"{Math.Max(1,b/1024)} KB"; } catch { SizeLabel="Size unavailable"; } }
}
public sealed class PageTile : WorkflowItem
{
    private bool _selected=true; private int _rotation; private BitmapSource? _thumbnail;
    public int PageNumber { get; init; }
    public BitmapSource? Thumbnail { get=>_thumbnail; set { _thumbnail=value; Changed(); } }
    public string PageLabel=>$"Page {PageNumber}";
    public bool IsSelected { get=>_selected; set { _selected=value; Changed(); } }
    public int Rotation { get=>_rotation; set { _rotation=value%360; Changed(); Changed(nameof(RotationLabel)); } }
    public string RotationLabel=>Rotation==0?"Original orientation":$"Rotated {Rotation}°";
}
public sealed class ImageFileItem : WorkflowItem
{
    private int _rotation;
    public string Path { get; init; } = "";
    public string Name=>System.IO.Path.GetFileName(Path);
    public BitmapImage? Thumbnail { get; init; }
    public string Dimensions { get; init; }="";
    public int Rotation { get=>_rotation; set { _rotation=value%360; Changed(); } }
}
