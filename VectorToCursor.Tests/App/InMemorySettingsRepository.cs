using VectorToCursor.Services.Settings;

namespace VectorToCursor.Tests.App;

internal sealed class InMemorySettingsRepository : ISettingsRepository
{
    // Tests must not ask GitHub for updates.
    private AppSettings _settings = new() { CheckForUpdatesOnStartup = false };

    public AppSettings Load() => _settings;

    public void Save(AppSettings settings) => _settings = settings;
}
