using AirToolkit.Services;
using AirToolkit.ViewModels;
using System.Windows.Media.Imaging;
using Xunit;

namespace AirToolkit.Tests;

public sealed class WorkflowViewModelTests
{
    private sealed class FakeInteraction : IUserInteractionService
    {
        public IReadOnlyList<string>? PickPdfFiles()=>null;
        public IReadOnlyList<string>? PickImageFiles()=>null;
        public string? PickSavePdf(string suggestedName,string? initialDirectory=null)=>null;
        public string? PickFolder(string title,string? initialDirectory=null)=>null;
        public bool Confirm(string message,string title)=>false;
        public void Warn(string message,string title="AirToolkit") { }
        public void OpenFile(string path) { }
        public void RevealFile(string path) { }
    }

    private sealed class FakeProcessing : IFileProcessingService
    {
        public PdfInspection Inspect(string file)=>new(3,"Ready");
        public string GetNonConflictingPath(string path)=>path;
        public void Merge(IReadOnlyList<string> inputs,string output,IProgress<MergeProgress>? progress,CancellationToken token)=>throw new NotImplementedException();
        public void ExtractPages(string input,string output,IReadOnlyList<PageSelection> pages,IProgress<OperationProgress>? progress,CancellationToken token)=>throw new NotImplementedException();
        public void RenderPageThumbnails(string pdfPath,int maxPages,Action<int,BitmapSource> onThumbnail,int width=190,int height=250)=>throw new NotImplementedException();
        public IReadOnlyList<string> SplitEveryPage(string input,string outputDirectory,IProgress<OperationProgress>? progress,CancellationToken token,Action<string>? outputCreated=null)=>throw new NotImplementedException();
        public IReadOnlyList<string> SplitByRanges(string input,string outputDirectory,IReadOnlyList<IReadOnlyList<int>> ranges,IProgress<OperationProgress>? progress,CancellationToken token,Action<string>? outputCreated=null)=>throw new NotImplementedException();
        public void ImagesToPdf(IReadOnlyList<string> images,string output,ImagePdfOptions options,IReadOnlyList<int>? rotations,IProgress<OperationProgress>? progress,CancellationToken token)=>throw new NotImplementedException();
    }

    private static (NavigationService Nav,FakeProcessing Processing,FakeInteraction Ui) Dependencies()
        =>(new NavigationService(),new FakeProcessing(),new FakeInteraction());

    [Fact]
    public async Task MergeViewModel_InspectsFilesAndMaintainsOrderInViewModel()
    {
        var d=Dependencies();var vm=new MergeViewModel(d.Nav,d.Processing,d.Ui);
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try
        {
            var first=Path.Combine(dir,"first.pdf");var second=Path.Combine(dir,"second.pdf");
            await File.WriteAllTextAsync(first,"fake");await File.WriteAllTextAsync(second,"fake");
            await vm.AddFilesAsync(new[]{first,second});
            Assert.True(vm.CanMerge);
            Assert.Equal(2,vm.Files.Count);
            vm.MoveDownCommand.Execute(vm.Files[0]);
            Assert.Equal("second.pdf",vm.Files[0].Name);
        }
        finally{Directory.Delete(dir,true);}
    }

    [Fact]
    public void SplitViewModel_SelectionAndPageOrderAreViewModelState()
    {
        var d=Dependencies();var vm=new SplitViewModel(d.Nav,d.Processing,d.Ui);
        var one=new PageTile{PageNumber=1};var two=new PageTile{PageNumber=2};
        vm.Pages.Add(one);vm.Pages.Add(two);
        two.IsSelected=false;vm.SelectionChanged();
        Assert.Equal("1 of 2 pages selected",vm.SelectedCountText);
        vm.MoveDownCommand.Execute(one);
        Assert.Equal(2,vm.Pages[0].PageNumber);
    }

    [Fact]
    public void ImagesViewModel_CollectionAndExportReadinessAreViewModelState()
    {
        var d=Dependencies();var vm=new ImagesToPdfViewModel(d.Nav,d.Processing,d.Ui);
        var first=new ImageFileItem{Path="first.png"};var second=new ImageFileItem{Path="second.png"};
        vm.Images.Add(first);vm.Images.Add(second);
        Assert.True(vm.CanConvert);
        vm.MoveDownCommand.Execute(first);
        Assert.Same(second,vm.Images[0]);
        vm.ClearCommand.Execute(null);
        Assert.False(vm.CanConvert);
    }
}
