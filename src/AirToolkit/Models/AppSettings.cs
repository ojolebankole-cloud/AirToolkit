namespace AirToolkit.Models;

public sealed class AppSettings
{
    public string DefaultOutputFolder { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    public bool RememberLastUsedFolder { get; set; } = true;
    public string LastUsedFolder { get; set; } = "";
    public string DefaultPageSize { get; set; } = "A4";
    public string DefaultImageOrientation { get; set; } = "Portrait";
    public string DefaultImageQuality { get; set; } = "Standard";
    public string Theme { get; set; } = "Light";
}
