using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using VectorToCursor.Conversion;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.ViewModels;

/// <summary>One SVG of the Convert page and its hotspot. Owns the artwork.</summary>
internal sealed partial class CursorFileViewModel : ObservableObject, IDisposable
{
    private readonly HotspotGrid? _grid;
    private bool _isSyncingText;

    private CursorFileViewModel(SvgSource source, ISvgArtwork? artwork, string? problem)
    {
        Source = source;
        Artwork = artwork;
        Problem = problem;
        IsAnimated = artwork?.LoopDuration is not null;
        CursorName = CursorFileKind.FileNameFor(source.Name, IsAnimated);
        Details = artwork is null ? "Skipped when you save the others" : Describe(artwork);
        if (artwork is not null)
            _grid = new HotspotGrid(artwork.Bounds, HotspotGrid.AnchorsOf(VisibleArea.Of(artwork)));
    }

    public SvgSource Source { get; }

    /// <summary>The artwork to preview, or <see langword="null"/> when the file can't be converted because of its <see cref="Problem"/>.</summary>
    public ISvgArtwork? Artwork { get; }

    public string? Problem { get; }

    public string Name => Source.Name;

    public string CursorName { get; }

    public string Details { get; }

    public bool IsAnimated { get; }

    public bool IsUsable => Artwork is not null;

    public bool HasProblem => Artwork is null;

    public bool NeedsHotspot => IsUsable && Hotspot is null;

    public string Status => this switch
    {
        { HasProblem: true } => "Can't be converted",
        { Hotspot: null } => "Needs a hotspot",
        _ => $"Hotspot {HotspotX}, {HotspotY}{(IsAnimated ? " · Animated" : "")}",
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsHotspot))]
    public partial SvgPoint? Hotspot { get; set; }

    [ObservableProperty]
    public partial string HotspotXText { get; set; } = "";

    [ObservableProperty]
    public partial string HotspotYText { get; set; } = "";

    [ObservableProperty]
    public partial bool HasHotspotXError { get; private set; }

    [ObservableProperty]
    public partial bool HasHotspotYError { get; private set; }

    [ObservableProperty]
    public partial string? HotspotError { get; private set; }

    public IReadOnlyList<SvgPoint> Anchors => _grid?.Anchors ?? [];

    private string HotspotX => Hotspot is SvgPoint point && _grid is not null ? _grid.Format(point.X) : "";

    private string HotspotY => Hotspot is SvgPoint point && _grid is not null ? _grid.Format(point.Y) : "";

    public static CursorFileViewModel Load(ISvgLoader loader, SvgSource source)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(source);

        try
        {
            return new CursorFileViewModel(source, loader.Load(source), problem: null);
        }
        catch (CursorConversionException exception)
        {
            return new CursorFileViewModel(source, artwork: null, exception.Message);
        }
    }

    /// <summary>Whether <paramref name="source"/> is the same file, possibly with newer content.</summary>
    public bool IsSameFileAs(SvgSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return Source.LocalPath is null || source.LocalPath is null
            ? Source.LocalPath == source.LocalPath && Name == source.Name
            : string.Equals(Source.LocalPath, source.LocalPath, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Takes over the hotspot of an older version of the file, if it still lies inside the artwork.</summary>
    public void TakeHotspotFrom(CursorFileViewModel older)
    {
        ArgumentNullException.ThrowIfNull(older);

        if (older.Hotspot is SvgPoint hotspot && Artwork?.Bounds.SquareContains(hotspot) == true)
            Hotspot = hotspot;
    }

    /// <summary>Sets the hotspot from a position on the canvas; all values are fractions of its side.</summary>
    public void PickHotspot(double x, double y, double snapDistance, double tolerance) => Hotspot = _grid?.Pick(x, y, snapDistance, tolerance);

    public void MoveHotspot(int columns, int rows, int cellsPerSide) => Hotspot = _grid?.Move(Hotspot, columns, rows, cellsPerSide);

    /// <returns>Where <paramref name="point"/> lies on the canvas, as fractions of its side.</returns>
    public (double X, double Y) ToCanvas(SvgPoint point) => _grid?.ToCanvas(point) ?? default;

    /// <summary>Replaces what was typed by the hotspot that is set, once typing has ended.</summary>
    public void FinishTypingHotspot()
    {
        if (Hotspot is not null)
            ShowHotspot();
    }

    /// <summary>What a screen reader calls the file.</summary>
    public override string ToString() => $"{Name}, {Status}";

    public void Dispose() => Artwork?.Dispose();

    partial void OnHotspotChanged(SvgPoint? value)
    {
        if (!_isSyncingText)
            ShowHotspot();
        OnPropertyChanged(nameof(Status));
    }

    partial void OnHotspotXTextChanged(string value) => ReadTypedHotspot();

    partial void OnHotspotYTextChanged(string value) => ReadTypedHotspot();

    private void ShowHotspot()
    {
        _isSyncingText = true;
        HotspotXText = HotspotX;
        HotspotYText = HotspotY;
        _isSyncingText = false;
        ShowErrors(xIsValid: true, yIsValid: true);
    }

    private void ReadTypedHotspot()
    {
        if (_isSyncingText || Artwork is null)
            return;

        ArtworkBounds bounds = Artwork.Bounds;
        bool xIsValid = HotspotGrid.TryParse(HotspotXText, out double x) && bounds.SquareContains(new SvgPoint(x, bounds.MinY));
        bool yIsValid = HotspotGrid.TryParse(HotspotYText, out double y) && bounds.SquareContains(new SvgPoint(bounds.MinX, y));
        ShowErrors(xIsValid || string.IsNullOrWhiteSpace(HotspotXText), yIsValid || string.IsNullOrWhiteSpace(HotspotYText));
        if (!xIsValid || !yIsValid)
            return;

        // Showing the hotspot now would rewrite the text while it is being typed.
        _isSyncingText = true;
        Hotspot = new SvgPoint(x, y);
        _isSyncingText = false;
    }

    private void ShowErrors(bool xIsValid, bool yIsValid)
    {
        HasHotspotXError = !xIsValid;
        HasHotspotYError = !yIsValid;
        HotspotError = xIsValid && yIsValid ? null : $"Enter numbers within {Artwork?.Bounds.DescribeSquare()}.";
    }

    private string Describe(ISvgArtwork artwork)
    {
        string details = string.Create(CultureInfo.InvariantCulture, $"{artwork.Bounds.Width:0.##} × {artwork.Bounds.Height:0.##} units, saves as {CursorName}");
        return artwork.LoopDuration is TimeSpan loop ? string.Create(CultureInfo.InvariantCulture, $"Animated, {loop.TotalSeconds:0.##} s loop, {details}") : details;
    }
}
