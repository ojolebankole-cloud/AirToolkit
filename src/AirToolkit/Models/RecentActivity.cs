namespace AirToolkit.Models;

public sealed class RecentActivity
{
    public long Id { get; set; }
    public string FileName { get; set; } = "";
    public string Action { get; set; } = "";
    public string TimeLabel { get; set; } = "Just now";
    public string OperationType { get; set; } = "";
    public string InputFilesJson { get; set; } = "[]";
    public string OutputFileName { get; set; } = "";
    public DateTime ProcessedAt { get; set; } = DateTime.Now;
    /// <summary>Primary output path; for multi-output operations this is the output directory.</summary>
    public string FileLocation { get; set; } = "";
    public string Result { get; set; } = "Success";
    public string OutputFilesJson { get; set; } = "[]";
    public string ErrorMessage { get; set; } = "";
    public string OutputPath => FileLocation;
}
