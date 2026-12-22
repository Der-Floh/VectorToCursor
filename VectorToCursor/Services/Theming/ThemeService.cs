using Avalonia.Styling;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.Services.Theming;

internal sealed class ThemeService : IThemeService
{
    public void Apply(AppTheme theme) => Avalonia.Application.Current?.RequestedThemeVariant = theme switch
    {
        AppTheme.System => ThemeVariant.Default,
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown app theme."),
    };
}
