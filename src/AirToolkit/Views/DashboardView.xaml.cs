using System.Windows;
using System.Windows.Controls;

namespace AirToolkit.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void Merge_Click(object sender, RoutedEventArgs e) => Navigate("Merge");
    private void Split_Click(object sender, RoutedEventArgs e) => Navigate("Split");
    private void Images_Click(object sender, RoutedEventArgs e) => Navigate("Images");

    public void ApplySearch(string query)
    {
        var terms = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool Matches(params string[] searchable) => terms.Length == 0 ||
            terms.All(term => searchable.Any(value => value.Contains(term, StringComparison.OrdinalIgnoreCase)));

        var showMerge = Matches("Merge PDFs", "combine documents", "join files", "concatenate", "merge");
        var showSplit = Matches("Split PDF", "extract pages", "page ranges", "separate document", "split");
        var showImages = Matches("Images to PDF", "image jpg jpeg png pictures convert", "photo", "image conversion");

        MergeCard.Visibility = showMerge ? Visibility.Visible : Visibility.Collapsed;
        SplitCard.Visibility = showSplit ? Visibility.Visible : Visibility.Collapsed;
        ImagesCard.Visibility = showImages ? Visibility.Visible : Visibility.Collapsed;

        var count = (showMerge ? 1 : 0) + (showSplit ? 1 : 0) + (showImages ? 1 : 0);
        ToolCountText.Text = $"{count} {(count == 1 ? "TOOL" : "TOOLS")}";
        NoToolResults.Visibility = count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Navigate(string destination)
    {
        if (Window.GetWindow(this) is MainWindow window)
            window.NavigateTo(destination);
    }
}
