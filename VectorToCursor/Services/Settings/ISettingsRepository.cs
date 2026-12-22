namespace VectorToCursor.Services.Settings;

internal interface ISettingsRepository
{
    AppSettings Load();

    void Save(AppSettings settings);
}
