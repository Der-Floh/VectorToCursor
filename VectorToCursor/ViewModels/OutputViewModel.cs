using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.ViewModels;

internal sealed partial class OutputViewModel : ObservableObject
{
    private const int BytesPerKilobyte = 1024;

    private readonly ISettingsService _settingsService;
    private readonly ObservableCollection<CursorFileViewModel> _files;

    public OutputViewModel(ISettingsService settingsService, ConvertViewModel convert)
    {
        ArgumentNullException.ThrowIfNull(settingsService);
        ArgumentNullException.ThrowIfNull(convert);

        _settingsService = settingsService;
        _files = convert.Files;
        SelectedImageFormat = ImageFormats.First(choice => choice.Value == Options.ImageFormat);
        BleedPercent = Options.Bleed.Value;
        SelectedFrameRate = FrameRates.First(choice => choice.Value == Options.FrameRate);
        foreach (int size in CursorSizes.Default.Values.Union(Options.Sizes.Values).Order())
            Sizes.Add(new SizeChoice(size, Options.Sizes.Values.Contains(size), OnSizeToggled));
        _files.CollectionChanged += OnFilesChanged;
    }

    public static double MinimumBleedPercent => BleedPercentage.Minimum;

    public static double MaximumBleedPercent => BleedPercentage.Maximum;

    public IReadOnlyList<Choice<CursorImageFormat?>> ImageFormats { get; } =
    [
        new("Automatic (default)", null),
        new("BMP", CursorImageFormat.Bmp),
        new("PNG", CursorImageFormat.Png),
    ];

    public IReadOnlyList<Choice<FrameRate>> FrameRates { get; } =
        [.. FrameRate.All.Select(rate => new Choice<FrameRate>(rate == FrameRate.Default ? $"{rate} fps (default)" : $"{rate} fps", rate))];

    /// <summary>The default sizes, and every other one that was added.</summary>
    public ObservableCollection<SizeChoice> Sizes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCustomSizeError))]
    public partial string CustomSizeText { get; set; } = "";

    [ObservableProperty]
    public partial Choice<CursorImageFormat?>? SelectedImageFormat { get; set; }

    [ObservableProperty]
    public partial double BleedPercent { get; set; }

    [ObservableProperty]
    public partial Choice<FrameRate>? SelectedFrameRate { get; set; }

    public bool HasCustomSizeError => CustomSizeText.Length > 0 && !TryReadCustomSize(out _);

    /// <summary>Why Windows would refuse the animated cursors, or <see langword="null"/> when it wouldn't.</summary>
    public string? BmpWarning
    {
        get
        {
            if (Options.ImageFormat != CursorImageFormat.Bmp || !_files.Any(file => file.IsAnimated) || AniFrameLimit.FindBmpImageBeyondLimit(Options.Sizes) is not AniFrameLimit.FrameImage image)
                return null;

            return string.Create(CultureInfo.InvariantCulture, $"Windows refuses an animation when an image starts 64 KB or more into its frame, and here the {image.Size} px image starts at {image.Offset / BytesPerKilobyte} KB. Choose Automatic or PNG, or turn off some sizes.");
        }
    }

    public bool HasBmpWarning => BmpWarning is not null;

    private OutputOptions Options => _settingsService.Current.Output;

    [RelayCommand]
    private void AddCustomSize()
    {
        if (!TryReadCustomSize(out int size))
            return;

        CustomSizeText = "";
        if (Sizes.All(choice => choice.Size != size))
            Sizes.Insert(Sizes.Count(choice => choice.Size < size), new SizeChoice(size, isSelected: false, OnSizeToggled));
        Sizes.Single(choice => choice.Size == size).IsSelected = true;
    }

    partial void OnSelectedImageFormatChanged(Choice<CursorImageFormat?>? value)
    {
        if (value is not null)
            Update(options => options with { ImageFormat = value.Value });
    }

    partial void OnBleedPercentChanged(double value)
    {
        if (BleedPercentage.TryCreate(value, out BleedPercentage bleed))
            Update(options => options with { Bleed = bleed });
    }

    partial void OnSelectedFrameRateChanged(Choice<FrameRate>? value)
    {
        if (value is not null)
            Update(options => options with { FrameRate = value.Value });
    }

    private void OnSizeToggled(SizeChoice toggled)
    {
        // A cursor needs at least one size, so the last one stays on.
        if (!CursorSizes.TryCreate([.. Sizes.Where(choice => choice.IsSelected).Select(choice => choice.Size)], out CursorSizes? sizes))
        {
            toggled.IsSelected = true;
            return;
        }

        if (!toggled.IsSelected && !CursorSizes.Default.Values.Contains(toggled.Size))
            Sizes.Remove(toggled);
        Update(options => options with { Sizes = sizes });
    }

    private bool TryReadCustomSize(out int size) =>
        int.TryParse(CustomSizeText, NumberStyles.Integer, CultureInfo.InvariantCulture, out size) && size is >= CursorSizes.Minimum and <= CursorSizes.Maximum;

    private void Update(Func<OutputOptions, OutputOptions> change)
    {
        _settingsService.Update(settings => settings with { Output = change(settings.Output) });
        NotifyBmpWarningChanged();
    }

    private void OnFilesChanged(object? sender, NotifyCollectionChangedEventArgs e) => NotifyBmpWarningChanged();

    private void NotifyBmpWarningChanged()
    {
        OnPropertyChanged(nameof(BmpWarning));
        OnPropertyChanged(nameof(HasBmpWarning));
    }
}
