using VectorToCursor.Services.Settings;
using VectorToCursor.Tests.App;

namespace VectorToCursor.Tests.Services;

public sealed class SettingsServiceTests
{
    private readonly InMemorySettingsRepository _repository = new();
    private readonly List<AppSettings> _changes = [];

    [Fact]
    public void Update_Change_IsSavedAndAnnounced()
    {
        SettingsService service = CreateService();

        service.Update(settings => settings with { Theme = AppTheme.Dark });

        Assert.Equal(AppTheme.Dark, service.Current.Theme);
        Assert.Equal(AppTheme.Dark, _repository.Load().Theme);
        Assert.Same(service.Current, Assert.Single(_changes));
    }

    [Fact]
    public void Update_SameValue_IsNotAnnounced()
    {
        SettingsService service = CreateService();

        service.Update(settings => settings with { Theme = settings.Theme });

        Assert.Empty(_changes);
    }

    private SettingsService CreateService()
    {
        SettingsService service = new(_repository);
        service.Changed += (_, settings) => _changes.Add(settings);
        return service;
    }
}
