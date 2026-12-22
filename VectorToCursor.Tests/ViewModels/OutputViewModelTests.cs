using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Services.Settings;
using VectorToCursor.Tests.App;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Tests.ViewModels;

public sealed class OutputViewModelTests(HeadlessApp app)
{
    [Fact]
    public Task Defaults_AreShown() => RunAsync((window, viewModel) =>
    {
        Assert.Null(viewModel.SelectedImageFormat?.Value);
        Assert.Equal(FrameRate.Default, viewModel.SelectedFrameRate?.Value);
        Assert.Equal(BleedPercentage.Default.Value, viewModel.BleedPercent);
        Assert.Equal(CursorSizes.Default.Values, viewModel.Sizes.Where(size => size.IsSelected).Select(size => size.Size));
        Assert.Equal(OutputOptions.Default, Options(window));
    });

    [Fact]
    public Task Choices_AreStored() => RunAsync((window, viewModel) =>
    {
        viewModel.SelectedImageFormat = viewModel.ImageFormats.Single(choice => choice.Value == CursorImageFormat.Png);
        viewModel.SelectedFrameRate = viewModel.FrameRates.Single(choice => choice.Value == new FrameRate(60));
        viewModel.BleedPercent = 10;
        viewModel.Sizes[0].IsSelected = false;

        OutputOptions options = Options(window);
        Assert.Equal(CursorImageFormat.Png, options.ImageFormat);
        Assert.Equal(new FrameRate(60), options.FrameRate);
        Assert.Equal(new BleedPercentage(10), options.Bleed);
        Assert.Equal(CursorSizes.Default.Values.Skip(1), options.Sizes.Values);
    });

    [Fact]
    public Task BleedPercent_EmptyBox_KeepsTheStoredValue() => RunAsync((window, viewModel) =>
    {
        viewModel.BleedPercent = double.NaN;

        Assert.Equal(BleedPercentage.Default, Options(window).Bleed);
    });

    [Fact]
    public Task Sizes_LastSelectedOne_StaysOn() => RunAsync((window, viewModel) =>
    {
        foreach (SizeChoice size in viewModel.Sizes)
            size.IsSelected = false;

        Assert.Equal([256], viewModel.Sizes.Where(size => size.IsSelected).Select(size => size.Size));
        Assert.Equal([256], Options(window).Sizes.Values);
    });

    [Fact]
    public Task AddCustomSize_InsertsItInOrderAndTurningItOffRemovesIt() => RunAsync((window, viewModel) =>
    {
        viewModel.CustomSizeText = "40";
        viewModel.AddCustomSizeCommand.Execute(null);

        Assert.Equal([32, 40, 48, 64, 96, 128, 256], viewModel.Sizes.Select(size => size.Size));
        Assert.Contains(40, Options(window).Sizes.Values);
        Assert.Equal("", viewModel.CustomSizeText);

        viewModel.Sizes[1].IsSelected = false;
        Assert.Equal(CursorSizes.Default.Values, viewModel.Sizes.Select(size => size.Size));
        Assert.Equal(CursorSizes.Default.Values, Options(window).Sizes.Values);
    });

    [Theory]
    [InlineData("", false)]
    [InlineData("0", true)]
    [InlineData("257", true)]
    [InlineData("big", true)]
    public Task AddCustomSize_UnusableText_ChangesNothing(string text, bool isError) => RunAsync((window, viewModel) =>
    {
        viewModel.CustomSizeText = text;
        viewModel.AddCustomSizeCommand.Execute(null);

        Assert.Equal(isError, viewModel.HasCustomSizeError);
        Assert.Equal(OutputOptions.Default, Options(window));
    });

    [Fact]
    public Task BmpWarning_IsShownWhileWindowsWouldRefuseAnAnimation() => app.RunAsync(async window =>
    {
        OutputViewModel viewModel = window.Get<OutputViewModel>();
        viewModel.SelectedImageFormat = viewModel.ImageFormats.Single(choice => choice.Value == CursorImageFormat.Bmp);
        Assert.Null(viewModel.BmpWarning);

        await window.Get<ConvertViewModel>().AddAsync([TestFiles.PathOf("css-blink.svg")]);
        Assert.Contains("the 128 px image starts at 67 KB", viewModel.BmpWarning);

        foreach (SizeChoice size in viewModel.Sizes.Where(size => size.Size > 64).ToList())
            size.IsSelected = false;
        Assert.Null(viewModel.BmpWarning);
    });

    private Task RunAsync(Action<TestWindow, OutputViewModel> test) => app.RunAsync(window =>
    {
        test(window, window.Get<OutputViewModel>());
        return Task.CompletedTask;
    });

    private static OutputOptions Options(TestWindow window) => window.Get<ISettingsService>().Current.Output;
}
