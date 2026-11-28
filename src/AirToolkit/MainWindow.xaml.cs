using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AirToolkit.Services;
using AirToolkit.Views;
using AirToolkit.ViewModels;
using System.Diagnostics;
using System.IO;

namespace AirToolkit;

public partial class MainWindow : Window
{
    private ICollectionView? _recentView;
    private DispatcherTimer? _toastTimer;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = AppServices.Get<MainWindowViewModel>();
        RecentList.ItemsSource = AppSession.RecentItems;
        AppServices.Get<NavigationService>().Navigated += Navigation_Navigated;
        _recentView = CollectionViewSource.GetDefaultView(AppSession.RecentItems);
        _recentView.Filter = MatchesSearch;
        AppSession.RecentItems.CollectionChanged += (_, _) => UpdateRecentEmptyState();
        UpdateRecentEmptyState();
        AppServices.Get<NavigationService>().Navigate(AppPage.Dashboard);
    }


    public void ShowToast(string message, bool success = true)
    {
        ToastMessage.Text = message;
        ToastGlyph.Text = success ? "✓" : "!";
        ToastHost.Background = new SolidColorBrush(success
            ? Color.FromRgb(23, 59, 50)
            : Color.FromRgb(117, 40, 48));
        ToastHost.Visibility = Visibility.Visible;
        ToastHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));

        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.6) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(220));
            fade.Completed += (_, _) => ToastHost.Visibility = Visibility.Collapsed;
            ToastHost.BeginAnimation(OpacityProperty, fade);
        };
        _toastTimer.Start();
    }

    private bool MatchesSearch(object item)
    {
        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(query)) return true;
        return item is AirToolkit.Models.RecentActivity activity &&
               (activity.FileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                activity.Action.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                activity.InputFilesJson.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                activity.Result.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                activity.OutputFilesJson.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    public void RefreshRecentActivity()
    {
        _recentView?.Refresh(); UpdateRecentEmptyState();
    }

    private void RecentList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (RecentList.SelectedItem is not AirToolkit.Models.RecentActivity activity || string.IsNullOrWhiteSpace(activity.FileLocation)) return;
        try
        {
            if (File.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo(activity.FileLocation) { UseShellExecute = true });
            else if (Directory.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{activity.FileLocation}\"") { UseShellExecute = true });
            else ShowToast("This output is no longer available at its saved location.", false);
        }
        catch (Exception ex) { AppLogger.Error("Could not open recent output", ex); ShowToast("Could not open this output: " + ex.Message, false); }
    }

    private void OpenRecent_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as MenuItem)?.DataContext is not AirToolkit.Models.RecentActivity activity) return;
        OpenRecentOutput(activity);
    }

    private void ShowRecentFolder_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as MenuItem)?.DataContext is not AirToolkit.Models.RecentActivity activity) return;
        try
        {
            if (File.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{activity.FileLocation}\"") { UseShellExecute = true });
            else if (Directory.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{activity.FileLocation}\"") { UseShellExecute = true });
            else ShowToast("This output is no longer available at its saved location.", false);
        }
        catch (Exception ex) { AppLogger.Error("Could not locate recent output", ex); ShowToast("Could not locate this output: " + ex.Message, false); }
    }

    private void OpenRecentOutput(AirToolkit.Models.RecentActivity activity)
    {
        try
        {
            if (File.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo(activity.FileLocation) { UseShellExecute = true });
            else if (Directory.Exists(activity.FileLocation)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{activity.FileLocation}\"") { UseShellExecute = true });
            else ShowToast("This output is no longer available at its saved location.", false);
        }
        catch (Exception ex) { AppLogger.Error("Could not open recent output", ex); ShowToast("Could not open this output: " + ex.Message, false); }
    }

    private void UpdateRecentEmptyState()
    {
        var hasItems = AppSession.RecentItems.Count > 0;
        RecentEmptyState.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
        RecentList.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowView(UserControl view, string title, string subtitle, Button activeButton)
    {
        PageHeading.Text = title;
        PageSubtitle.Text = subtitle;
        SetActiveNavigation(activeButton);

        WorkspaceHost.Opacity = 0;
        WorkspaceHost.Content = view;
        ThemeService.Apply(AppSession.Settings.Theme);
        Dispatcher.BeginInvoke(new Action(() => ThemeService.Apply(AppSession.Settings.Theme)), DispatcherPriority.Loaded);
        if (view is DashboardView dashboard)
            dashboard.ApplySearch(SearchBox.Text);
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(210))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        WorkspaceHost.BeginAnimation(OpacityProperty, fade);
        var slide = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(230))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        WorkspaceHost.RenderTransform = new TranslateTransform();
        WorkspaceHost.RenderTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void SetActiveNavigation(Button active)
    {
        foreach (var button in new[] { HomeNav, MergeNav, SplitNav, ImagesNav, InspectorNav, BatchNav, SmartPackNav, CompressionNav, NumberingNav, SettingsNav })
        {
            button.Background = Brushes.Transparent;
            button.Foreground = new SolidColorBrush(Color.FromRgb(102, 116, 138));
            button.FontWeight = FontWeights.Medium;
        }

        var activeBrush = new SolidColorBrush(Colors.Transparent);
        active.Background = activeBrush;
        activeBrush.BeginAnimation(SolidColorBrush.ColorProperty,
            new ColorAnimation(Color.FromRgb(234, 241, 255), TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        active.Foreground = new SolidColorBrush(Color.FromRgb(40, 100, 232));
        active.FontWeight = FontWeights.SemiBold;
    }

    public void NavigateTo(string destination)
    {
        switch (destination)
        {
            case "Merge": AppServices.Get<NavigationService>().Navigate(AppPage.Merge); break;
            case "Split": AppServices.Get<NavigationService>().Navigate(AppPage.Split); break;
            case "Images": AppServices.Get<NavigationService>().Navigate(AppPage.Images); break;
            case "Settings": AppServices.Get<NavigationService>().Navigate(AppPage.Settings); break;
            case "Inspector": AppServices.Get<NavigationService>().Navigate(AppPage.Inspector); break;
            case "Batch": AppServices.Get<NavigationService>().Navigate(AppPage.Batch); break;
            case "SmartPack": AppServices.Get<NavigationService>().Navigate(AppPage.SmartPack); break;
            case "Compression": AppServices.Get<NavigationService>().Navigate(AppPage.Compression); break;
            case "Numbering": AppServices.Get<NavigationService>().Navigate(AppPage.Numbering); break;
            default: AppServices.Get<NavigationService>().Navigate(AppPage.Dashboard); break;
        }
    }

    private void Navigation_Navigated(object? sender, AppPage page)
    {
        switch (page)
        {
            case AppPage.Merge: ShowMerge(); break;
            case AppPage.Split: ShowSplit(); break;
            case AppPage.Images: ShowImages(); break;
            case AppPage.Settings: ShowSettings(); break;
            case AppPage.Inspector: ShowInspector(); break;
            case AppPage.Batch: ShowBatch(); break;
            case AppPage.SmartPack: ShowAdvanced("Smart Document Pack", "Combine PDFs into an organised pack", SmartPackNav, 0); break;
            case AppPage.Compression: ShowAdvanced("PDF Compression", "Compare rewritten PDF output sizes", CompressionNav, 1); break;
            case AppPage.Numbering: ShowAdvanced("PDF Page Numbering", "Add page numbers to a new PDF copy", NumberingNav, 2); break;
            default: ShowDashboard(); break;
        }
    }

    private void ShowDashboard()
    {
        var view = new DashboardView { DataContext = AppServices.Get<DashboardViewModel>() };
        ShowView(view, "Dashboard", "Your everyday PDF workspace", HomeNav);
    }

    private void ShowMerge()
    {
        var view = new MergeView { DataContext = AppServices.Get<MergeViewModel>() };
        ShowView(view, "Merge PDFs", "Bring multiple documents together", MergeNav);
    }

    private void ShowSplit()
    {
        var view = new SplitView { DataContext = AppServices.Get<SplitViewModel>() };
        ShowView(view, "Split PDF", "Extract exactly the pages you need", SplitNav);
    }

    private void ShowImages()
    {
        var view = new ImagesToPdfView { DataContext = AppServices.Get<ImagesToPdfViewModel>() };
        ShowView(view, "Images to PDF", "Turn pictures into a polished document", ImagesNav);
    }

    private void ShowInspector()
    {
        var view = new PdfInspectorView { DataContext = AppServices.Get<PdfInspectorViewModel>() };
        ShowView(view, "PDF Quick Inspector", "Inspect document information without modifying the PDF", InspectorNav);
    }

    private void ShowBatch()
    {
        var view = new BatchProcessingView { DataContext = AppServices.Get<BatchProcessingViewModel>() };
        ShowView(view, "Batch Processing Centre", "Manage multiple document-processing jobs", BatchNav);
    }

    private void ShowAdvanced(string title, string subtitle, Button active, int tabIndex)
    {
        var vm = AppServices.Get<AdvancedPdfToolsViewModel>();
        vm.SelectedToolIndex = tabIndex;
        var view = new AdvancedPdfToolsView { DataContext = vm };
        ShowView(view, title, subtitle, active);
    }

    private void ShowSettings()
    {
        var view = new SettingsView();
        ShowView(view, "Settings", "Make AirToolkit work the way you like", SettingsNav);
    }

    private void HomeNav_Click(object sender, RoutedEventArgs e) => AppServices.Get<NavigationService>().Navigate(AppPage.Dashboard);
    private void MergeNav_Click(object sender, RoutedEventArgs e) => AppServices.Get<NavigationService>().Navigate(AppPage.Merge);
    private void SplitNav_Click(object sender, RoutedEventArgs e) => AppServices.Get<NavigationService>().Navigate(AppPage.Split);
    private void ImagesNav_Click(object sender, RoutedEventArgs e) => AppServices.Get<NavigationService>().Navigate(AppPage.Images);
    private void SettingsNav_Click(object sender, RoutedEventArgs e) =>
        AppServices.Get<NavigationService>().Navigate(AppPage.Settings);

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _recentView?.Refresh();
        if (WorkspaceHost?.Content is DashboardView dashboard)
            dashboard.ApplySearch(SearchBox.Text);
    }

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (RightRailColumn is null) return;
        RightRailColumn.Width = ActualWidth < 1160 ? new GridLength(0) : new GridLength(270);
        RightRail.Visibility = ActualWidth < 1160 ? Visibility.Collapsed : Visibility.Visible;
    }
}
