using AirToolkit.Models;

namespace AirToolkit.Services;

public static class SettingsValidator
{
    public static AppSettings Normalize(AppSettings? value)
    {
        var defaults = new AppSettings();
        value ??= defaults;
        value.DefaultOutputFolder = NormalizeFolder(value.DefaultOutputFolder, defaults.DefaultOutputFolder);
        value.LastUsedFolder = NormalizeFolder(value.LastUsedFolder, "");
        value.DefaultPageSize = OneOf(value.DefaultPageSize, "A4", "A3", "Letter", "OriginalImage");
        value.DefaultImageOrientation = OneOf(value.DefaultImageOrientation, "Portrait", "Landscape");
        value.DefaultImageQuality = OneOf(value.DefaultImageQuality, "Standard", "High");
        value.Theme = OneOf(value.Theme, "Light", "Dark", "System");
        return value;
    }

    public static string NormalizeFolder(string? path, string fallback)
    {
        if (string.IsNullOrWhiteSpace(path)) return fallback;
        try { return Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Trim())); }
        catch { return fallback; }
    }

    private static string OneOf(string? value, params string[] allowed) =>
        allowed.FirstOrDefault(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)) ?? allowed[0];
}
