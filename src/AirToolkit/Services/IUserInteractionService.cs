using Microsoft.Win32;
using System.Diagnostics;
using System.Windows;

namespace AirToolkit.Services;

/// <summary>UI boundary for native dialogs. ViewModels depend on this abstraction, never on WPF dialog classes.</summary>
public interface IUserInteractionService
{
    IReadOnlyList<string>? PickPdfFiles();
    IReadOnlyList<string>? PickImageFiles();
    string? PickSavePdf(string suggestedName, string? initialDirectory = null);
    string? PickFolder(string title, string? initialDirectory = null);
    bool Confirm(string message, string title);
    void Warn(string message, string title = "AirToolkit");
    void OpenFile(string path);
    void RevealFile(string path);
}

public sealed class WpfUserInteractionService : IUserInteractionService
{
    public IReadOnlyList<string>? PickPdfFiles()
    {
        var dialog = new OpenFileDialog { Filter = "PDF files (*.pdf)|*.pdf", Multiselect = true, Title = "Select PDF files" };
        return dialog.ShowDialog() == true ? dialog.FileNames : null;
    }
    public IReadOnlyList<string>? PickImageFiles()
    {
        var dialog = new OpenFileDialog { Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff;*.gif", Multiselect = true, Title = "Select images" };
        return dialog.ShowDialog() == true ? dialog.FileNames : null;
    }
    public string? PickSavePdf(string suggestedName, string? initialDirectory = null)
    {
        var dialog = new SaveFileDialog { Filter = "PDF document (*.pdf)|*.pdf", FileName = suggestedName, DefaultExt = ".pdf", AddExtension = true, OverwritePrompt = true, InitialDirectory = Directory.Exists(initialDirectory) ? initialDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
    public string? PickFolder(string title, string? initialDirectory = null)
    {
        var dialog = new OpenFolderDialog { Title = title, Multiselect = false, InitialDirectory = Directory.Exists(initialDirectory) ? initialDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
    public bool Confirm(string message, string title) => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    public void Warn(string message, string title = "AirToolkit") => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    public void OpenFile(string path) { if (!File.Exists(path)) throw new FileNotFoundException("The output file could not be found.", path); Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
    public void RevealFile(string path)
    {
        if (File.Exists(path)) Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        else if (Directory.Exists(path)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        else throw new FileNotFoundException("The saved output location is no longer available.", path);
    }
}
