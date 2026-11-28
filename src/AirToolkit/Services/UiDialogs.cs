using System.Windows;

namespace AirToolkit.Services;

public static class UiDialogs
{
    public static void ShowInformation(Window? owner, string message, string title = "AirToolkit")
        => MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void ShowWarning(Window? owner, string message, string title = "AirToolkit")
        => MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static void ShowError(Window? owner, string message, string title = "AirToolkit")
        => MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public static bool Confirm(Window? owner, string message, string title = "Confirm")
        => MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
