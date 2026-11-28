using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AirToolkit.Services;

/// <summary>Applies Light, Dark and Windows System themes without destroying original semantic/accent colours.</summary>
public static class ThemeService
{
    private sealed class Snapshot
    {
        public Brush? ControlBackground { get; init; }
        public Brush? ControlForeground { get; init; }
        public Brush? BorderBackground { get; init; }
        public Brush? BorderBrush { get; init; }
        public Brush? TextForeground { get; init; }
    }
    private static readonly ConditionalWeakTable<DependencyObject, Snapshot> Originals = new();

    public static void Apply(string theme)
    {
        var dark = theme.Equals("Dark", StringComparison.OrdinalIgnoreCase) ||
                   (theme.Equals("System", StringComparison.OrdinalIgnoreCase) && IsWindowsDarkMode());
        var resources = Application.Current.Resources;
        resources["InkBrush"] = Brush(dark ? "#F0F3F8" : "#18243A");
        resources["MutedBrush"] = Brush(dark ? "#A8B2C2" : "#7B8799");
        resources["LineBrush"] = Brush(dark ? "#344154" : "#E8EDF4");
        resources["PanelBrush"] = Brush(dark ? "#202A39" : "#FFFFFF");
        resources["CanvasBrush"] = Brush(dark ? "#151D29" : "#F1F5FA");
        resources["SoftBlueBrush"] = Brush(dark ? "#263A5C" : "#EEF4FF");
        if (Application.Current.MainWindow is Window window)
        {
            window.Background = Brush(dark ? "#151D29" : "#EAF1F9");
            window.Foreground = Brush(dark ? "#F0F3F8" : "#18243A");
            ApplyTree(window, dark);
        }
    }

    private static void ApplyTree(DependencyObject node, bool dark)
    {
        if (node is Control control && node is not Window)
        {
            var snapshot = Originals.GetValue(node, _ => new Snapshot { ControlBackground = control.Background, ControlForeground = control.Foreground });
            control.Background = dark ? Transform(snapshot.ControlBackground, "#202A39", "#151D29") : snapshot.ControlBackground;
            control.Foreground = dark ? Transform(snapshot.ControlForeground, "#E8EEF7", "#E8EEF7", foreground: true) : snapshot.ControlForeground;
        }
        if (node is Border border)
        {
            var snapshot = Originals.GetValue(node, _ => new Snapshot { BorderBackground = border.Background, BorderBrush = border.BorderBrush });
            border.Background = dark ? Transform(snapshot.BorderBackground, "#202A39", "#151D29") : snapshot.BorderBackground;
            border.BorderBrush = dark ? Transform(snapshot.BorderBrush, "#344154", "#344154") : snapshot.BorderBrush;
        }
        if (node is TextBlock text)
        {
            var snapshot = Originals.GetValue(node, _ => new Snapshot { TextForeground = text.Foreground });
            text.Foreground = dark ? Transform(snapshot.TextForeground, "#E8EEF7", "#E8EEF7", foreground: true) : snapshot.TextForeground;
        }
        if (node is not Visual && node is not System.Windows.Media.Media3D.Visual3D) return;
        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++) ApplyTree(VisualTreeHelper.GetChild(node, i), dark);
    }

    private static Brush? Transform(Brush? source, string replacement, string alternate, bool foreground = false)
    {
        if (source is not SolidColorBrush solid || solid.Color.A == 0) return source;
        var c = solid.Color;
        var r = c.R / 255d; var g = c.G / 255d; var b = c.B / 255d;
        var max = Math.Max(r, Math.Max(g, b)); var min = Math.Min(r, Math.Min(g, b));
        var brightness = (max + min) / 2d; var delta = max - min;
        var saturation = delta == 0 ? 0 : delta / (1d - Math.Abs(2d * brightness - 1d));
        if (foreground && brightness < .48 && saturation < .34) return Brush(replacement);
        if (!foreground && brightness > .82 && saturation < .20) return Brush(brightness > .94 ? alternate : replacement);
        if (!foreground && brightness < .25 && saturation < .18) return Brush("#344154");
        return source;
    }

    private static SolidColorBrush Brush(string value) => new((Color)ColorConverter.ConvertFromString(value));
    private static bool IsWindowsDarkMode()
    {
        try { using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"); return Convert.ToInt32(key?.GetValue("AppsUseLightTheme") ?? 1) == 0; }
        catch { return false; }
    }
}
