using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using FluentAvalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Rendering;
using VectorToCursor.Saving;
using VectorToCursor.Services.Launching;
using VectorToCursor.Services.Lifetime;
using VectorToCursor.Services.Logging;
using VectorToCursor.Services.Navigation;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;
using VectorToCursor.Services.Storage;
using VectorToCursor.Services.Theming;
using VectorToCursor.Services.TopLevels;
using VectorToCursor.Services.Updates;
using VectorToCursor.ViewModels;
using VectorToCursor.Views;

namespace VectorToCursor;

internal sealed partial class App : Avalonia.Application
{
    private const string WindowsDefaultAccentColor = "#0078D4";

    private readonly Action<IServiceCollection>? _configurePlatformServices;

    public App()
    {
    }

    public App(Action<IServiceCollection> configurePlatformServices)
    {
        ArgumentNullException.ThrowIfNull(configurePlatformServices);

        _configurePlatformServices = configurePlatformServices;
    }

    /// <summary>The services the app runs on, once the framework is initialized.</summary>
    public IServiceProvider? Services { get; private set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        // A web page can't ask Windows for the user's accent color.
        if (OperatingSystem.IsBrowser())
            Styles.OfType<FluentAvaloniaTheme>().Single().CustomAccentColor = Color.Parse(WindowsDefaultAccentColor);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        ServiceProvider services = CreateServices();
        Services = services;
        ReportUnhandledExceptions(services.GetRequiredService<INotificationService>());
        services.GetRequiredService<IThemeService>().Apply(services.GetRequiredService<ISettingsService>().Current.Theme);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            ShowMainWindow(desktop, services);
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
            singleView.MainView = services.GetRequiredService<MainView>();

        base.OnFrameworkInitializationCompleted();
        _ = services.GetRequiredService<SettingsViewModel>().CheckForUpdatesOnStartAsync();
    }

    private static void ShowMainWindow(IClassicDesktopStyleApplicationLifetime desktop, IServiceProvider services)
    {
        desktop.MainWindow = services.GetRequiredService<MainWindow>();
        // Windows passes the files that are dropped on the app's icon or opened with it.
        desktop.MainWindow.Opened += (_, _) => _ = services.GetRequiredService<ConvertViewModel>().AddAsync(desktop.Args ?? []);
    }

    private ServiceProvider CreateServices()
    {
        ServiceCollection services = new();
        AddLogging(services);
        AddConversion(services);
        AddAppServices(services);
        AddViews(services);
        _configurePlatformServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static void AddLogging(ServiceCollection services) => services.AddLogging(builder =>
    {
        // The console logger writes from a thread of its own, which browsers don't have.
        if (OperatingSystem.IsBrowser())
            builder.AddProvider(new SynchronousConsoleLoggerProvider());
        else
            builder.AddConsole();
#if DEBUG
        builder.SetMinimumLevel(LogLevel.Debug);
#else
        builder.SetMinimumLevel(LogLevel.Warning);
#endif
    });

    private static void AddConversion(ServiceCollection services)
    {
        services.AddSingleton<ISvgLoader, SkiaSvgLoader>();
        services.AddSingleton<ICursorEncoder, CurEncoder>();
        services.AddSingleton<IAnimatedCursorEncoder, AniEncoder>();
        services.AddSingleton<ICursorConverter, CursorConverter>();
        services.AddSingleton<ICursorSaver, CursorSaver>();
    }

    private void AddAppServices(ServiceCollection services)
    {
        services.AddSingleton(new PlatformFeatures(HasLocalFiles: true, CanPickFolders: true));
        services.AddSingleton<ISettingsRepository, FileSettingsRepository>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<ITopLevelProvider, TopLevelProvider>();
        services.AddSingleton<IStorageService, StorageService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<ILauncherService, LauncherService>();
        services.AddSingleton<IAppLifetimeService>(new AppLifetimeService(ApplicationLifetime));
        services.AddSingleton<IGithubService, GithubService>();
        services.AddSingleton<IAppInstallation, StandaloneAppInstallation>();
        services.AddSingleton<IUpdateService, UpdateService>();
    }

    private static void AddViews(ServiceCollection services)
    {
        services.AddSingleton<ConvertViewModel>();
        services.AddSingleton<OutputViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddTransient<ConvertPage>();
        services.AddTransient<OutputPage>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<MainView>();
        services.AddTransient<MainWindow>();
    }

    private static void ReportUnhandledExceptions(INotificationService notificationService)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                notificationService.ShowError(exception.Message);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            notificationService.ShowError(e.Exception.GetBaseException().Message);
            e.SetObserved();
        };
    }
}
