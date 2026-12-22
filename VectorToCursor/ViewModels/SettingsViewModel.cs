using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;
using VectorToCursor.Services.Theming;
using VectorToCursor.Services.Updates;

namespace VectorToCursor.ViewModels;

internal sealed partial class SettingsViewModel : ViewModelBase
{
    private static readonly TimeSpan StartupCheckDelay = TimeSpan.FromSeconds(1);

    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly IUpdateService _updateService;

    public SettingsViewModel(ISettingsService settingsService, IThemeService themeService, IUpdateService updateService, INotificationService notificationService) : base(notificationService)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _updateService = updateService;

        AppSettings settings = settingsService.Current;
        Theme = Themes.First(choice => choice.Value == settings.Theme);
        UiScale = UiScales.FirstOrDefault(choice => choice.Value == settings.UiScalePercent) ?? UiScales.First(choice => choice.Value == AppSettings.DefaultUiScalePercent);
        CheckForUpdatesOnStartup = settings.CheckForUpdatesOnStartup;
        InstallUpdatesAutomatically = settings.InstallUpdatesAutomatically;
    }

    public IReadOnlyList<Choice<AppTheme>> Themes { get; } =
    [
        new("Use system setting", AppTheme.System),
        new("Light", AppTheme.Light),
        new("Dark", AppTheme.Dark),
    ];

    public IReadOnlyList<Choice<int>> UiScales { get; } =
        [.. new[] { 80, 90, 100, 110, 125, 150, 175, 200 }.Select(percent => new Choice<int>(percent == AppSettings.DefaultUiScalePercent ? $"{percent}% (default)" : $"{percent}%", percent))];

    public Uri RepositoryUri { get; } = new(AppInfo.RepositoryUrl);

    public string VersionText { get; } = $"Version {AppInfo.Version}";

    public bool CanCheckForUpdates => _updateService.IsSupported;

    public bool CanInstallUpdates => _updateService.CanInstallUpdates;

    public string CheckForUpdatesLabel => IsCheckingForUpdates ? "Checking…" : "Check for updates";

    [ObservableProperty]
    public partial Choice<AppTheme>? Theme { get; set; }

    [ObservableProperty]
    public partial Choice<int>? UiScale { get; set; }

    [ObservableProperty]
    public partial bool CheckForUpdatesOnStartup { get; set; }

    [ObservableProperty]
    public partial bool InstallUpdatesAutomatically { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CheckForUpdatesLabel))]
    public partial bool IsCheckingForUpdates { get; private set; }

    public Task CheckForUpdatesOnStartAsync() => RunGuardedAsync(async () =>
    {
        if (!CanCheckForUpdates || !_settingsService.Current.CheckForUpdatesOnStartup)
            return;

        await Task.Delay(StartupCheckDelay);
        await _updateService.CheckForUpdateAsync();
    });

    [RelayCommand]
    private Task CheckForUpdates() => RunGuardedAsync(async () =>
    {
        IsCheckingForUpdates = true;
        try
        {
            await _updateService.CheckForUpdateAsync(reportWhenUpToDate: true);
        }
        finally
        {
            IsCheckingForUpdates = false;
        }
    });

    partial void OnThemeChanged(Choice<AppTheme>? value)
    {
        if (value is null)
            return;

        _settingsService.Update(settings => settings with { Theme = value.Value });
        _themeService.Apply(value.Value);
    }

    partial void OnUiScaleChanged(Choice<int>? value)
    {
        if (value is not null)
            _settingsService.Update(settings => settings with { UiScalePercent = value.Value });
    }

    partial void OnCheckForUpdatesOnStartupChanged(bool value) => _settingsService.Update(settings => settings with { CheckForUpdatesOnStartup = value });

    partial void OnInstallUpdatesAutomaticallyChanged(bool value) => _settingsService.Update(settings => settings with { InstallUpdatesAutomatically = value });
}
