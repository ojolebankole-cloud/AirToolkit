using AirToolkit.Data;
using AirToolkit.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AirToolkit.Services;

/// <summary>Composition root for application services and screen view models.</summary>
public static class AppServices
{
    private static ServiceProvider? _provider;
    public static IServiceProvider Provider => _provider ?? throw new InvalidOperationException("Application services have not been configured.");

    public static void Configure()
    {
        var services = new ServiceCollection();
        services.AddSingleton<AppDataStore>(_ => AppSession.Store);
        services.AddSingleton<NavigationService>();
        services.AddSingleton<IUserInteractionService, WpfUserInteractionService>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<PdfInspectorService>();
        services.AddSingleton<PdfInspectorViewModel>();
        services.AddSingleton<BatchProcessingViewModel>();
        services.AddSingleton<AdvancedPdfToolsViewModel>();
        services.AddSingleton<IFileProcessingService, PdfFileProcessingService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<MergeViewModel>();
        services.AddSingleton<SplitViewModel>();
        services.AddSingleton<ImagesToPdfViewModel>();
        services.AddTransient<SettingsViewModel>(_ => new SettingsViewModel(AppSession.Settings, AppServices.Get<IUserInteractionService>()));
        _provider = services.BuildServiceProvider(validateScopes: true);
    }

    public static T Get<T>() where T : notnull => Provider.GetRequiredService<T>();
    public static void Dispose()
    {
        _provider?.Dispose();
        _provider = null;
    }
}
