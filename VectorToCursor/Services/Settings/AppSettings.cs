using VectorToCursor.Conversion;

namespace VectorToCursor.Services.Settings;

internal sealed record AppSettings
{
    public const int DefaultUiScalePercent = 100;

    public OutputOptions Output { get; init; } = OutputOptions.Default;

    public AppTheme Theme { get; init; } = AppTheme.System;

    public int UiScalePercent { get; init; } = DefaultUiScalePercent;

    public bool CheckForUpdatesOnStartup { get; init; } = true;

    public bool InstallUpdatesAutomatically { get; init; } = true;

    public WindowSize? WindowSize { get; init; }

    public double UiScale => UiScalePercent / 100d;
}
