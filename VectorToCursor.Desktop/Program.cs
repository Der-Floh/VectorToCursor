using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using VectorToCursor.Desktop.Installation;
using VectorToCursor.Services.Updates;
using Velopack;
using Velopack.Locators;

namespace VectorToCursor.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        VelopackApp.Build().RemoveCommandLineVersionFromPath().Run();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // The visual designer calls this too.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure(() => new App(AddPlatformServices))
        .UsePlatformDetect()
#if DEBUG
        .WithDeveloperTools()
#endif
        .WithInterFont()
        .LogToTrace();

    private static void AddPlatformServices(IServiceCollection services)
    {
        if (!OperatingSystem.IsWindows() || !VelopackLocator.IsCurrentSet || VelopackLocator.Current.CurrentlyInstalledVersion is null)
            return;

        services.AddSingleton(VelopackLocator.Current);
        services.AddSingleton<IAppInstallation, VelopackAppInstallation>();
    }
}
