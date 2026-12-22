using VectorToCursor.Services.Settings;

namespace VectorToCursor.Services.Theming;

internal interface IThemeService
{
    void Apply(AppTheme theme);
}
