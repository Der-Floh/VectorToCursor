namespace VectorToCursor.Services.Settings;

internal sealed class SettingsService(ISettingsRepository repository) : ISettingsService
{
    public AppSettings Current { get; private set; } = repository.Load();

    public event EventHandler<AppSettings>? Changed;

    public void Update(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        AppSettings updated = change(Current);
        if (updated == Current)
            return;

        Current = updated;
        repository.Save(updated);
        Changed?.Invoke(this, updated);
    }
}
