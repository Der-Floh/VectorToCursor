using System.Runtime.InteropServices.JavaScript;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.Browser;

internal static partial class Program
{
    private const string InterFontFamily = "fonts:Inter#Inter";

    private static Task Main() => BuildAvaloniaApp()
        .WithInterFont()
        .With(new FontManagerOptions { DefaultFamilyName = InterFontFamily })
        .StartBrowserAppAsync("out");

    // The visual designer calls this too.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure(() => new App(AddPlatformServices));

    private static void AddPlatformServices(IServiceCollection services)
    {
        services.AddSingleton<ISettingsRepository, BrowserSettingsRepository>();
        services.AddSingleton(new PlatformFeatures(HasLocalFiles: false, CanPickFolders: HasFolderPicker()));
    }

    // Avalonia reports that every browser can pick folders, but Firefox and Safari can't write to one.
    [JSImport("hasFolderPicker", "browser-features")]
    private static partial bool HasFolderPicker();
}
