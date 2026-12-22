using Avalonia;
using Avalonia.Headless;
using Microsoft.Extensions.DependencyInjection;
using VectorToCursor.Services.Launching;
using VectorToCursor.Services.Settings;
using VectorToCursor.Services.Storage;
using VectorToCursor.Tests.App;

[assembly: AssemblyFixture(typeof(HeadlessApp))]

namespace VectorToCursor.Tests.App;

/// <summary>Runs tests on the UI thread of the real app, which draws into memory instead of on a screen. Every test gets an app of its own.</summary>
public sealed class HeadlessApp : IDisposable
{
    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApp));

    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure(() => new VectorToCursor.App(AddTestServices))
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .WithInterFont();

    public void Dispose() => _session.Dispose();

    internal async Task RunAsync(Func<TestWindow, Task> test)
    {
        await _session.Dispatch(async () =>
        {
            using TestWindow window = new();
            await test(window);
            return true;
        }, TestContext.Current.CancellationToken);
        // This continues on the UI thread, on which the test runner would then wait forever for that very thread to end.
        await Task.Yield();
    }

    private static void AddTestServices(IServiceCollection services)
    {
        services.AddSingleton<ISettingsRepository, InMemorySettingsRepository>();
        services.AddSingleton<FakeStorageService>();
        services.AddSingleton<IStorageService>(provider => provider.GetRequiredService<FakeStorageService>());
        services.AddSingleton<FakeLauncherService>();
        services.AddSingleton<ILauncherService>(provider => provider.GetRequiredService<FakeLauncherService>());
    }
}
