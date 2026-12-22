using Avalonia.Styling;
using VectorToCursor.Services.Settings;
using VectorToCursor.Tests.App;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Tests.ViewModels;

public sealed class SettingsViewModelTests(HeadlessApp app)
{
    [Theory]
    [InlineData(nameof(AppTheme.Light))]
    [InlineData(nameof(AppTheme.Dark))]
    public Task Theme_IsAppliedAndStored(string theme) => app.RunAsync(window =>
    {
        SettingsViewModel viewModel = window.Get<SettingsViewModel>();

        viewModel.Theme = viewModel.Themes.Single(choice => choice.Value.ToString() == theme);

        Assert.Equal(theme, window.Window.ActualThemeVariant.Key);
        Assert.Equal(theme, window.Get<ISettingsService>().Current.Theme.ToString());
        return Task.CompletedTask;
    });

    [Fact]
    public Task Theme_SystemSetting_LeavesTheChoiceToTheSystem() => app.RunAsync(window =>
    {
        SettingsViewModel viewModel = window.Get<SettingsViewModel>();
        viewModel.Theme = viewModel.Themes.Single(choice => choice.Value == AppTheme.Dark);

        viewModel.Theme = viewModel.Themes.Single(choice => choice.Value == AppTheme.System);

        Assert.Equal(ThemeVariant.Default, Avalonia.Application.Current!.RequestedThemeVariant);
        return Task.CompletedTask;
    });

    [Fact]
    public Task UiScale_IsStored() => app.RunAsync(window =>
    {
        SettingsViewModel viewModel = window.Get<SettingsViewModel>();

        viewModel.UiScale = viewModel.UiScales.Single(choice => choice.Value == 150);

        Assert.Equal(1.5, window.Get<ISettingsService>().Current.UiScale);
        return Task.CompletedTask;
    });
}
