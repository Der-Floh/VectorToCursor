using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Views.Controls;

/// <summary>Shows artwork as it will look in the cursor: rendered to whole screen pixels and playing at the cursor's frame rate.</summary>
internal sealed class ArtworkView : Control
{
    // Animations with more pixels than this are scaled up instead, because every frame has to be drawn in time.
    private const double MaximumAnimatedPixels = 1024 * 1024;

    public static readonly StyledProperty<ISvgArtwork?> ArtworkProperty = AvaloniaProperty.Register<ArtworkView, ISvgArtwork?>(nameof(Artwork));

    public static readonly StyledProperty<FrameRate> FrameRateProperty = AvaloniaProperty.Register<ArtworkView, FrameRate>(nameof(FrameRate), FrameRate.Default);

    public static readonly StyledProperty<int> ImageSizeProperty = AvaloniaProperty.Register<ArtworkView, int>(nameof(ImageSize));

    public static readonly StyledProperty<CanvasView?> ViewProperty = AvaloniaProperty.Register<ArtworkView, CanvasView?>(nameof(View));

    private WriteableBitmap? _bitmap;
    private Frame? _drawnFrame;
    private AnimationTimeline? _timeline;
    private int _frameIndex;
    private double _screenScale = 1;
    private bool _isPlaying;

    static ArtworkView()
    {
        AffectsMeasure<ArtworkView>(ImageSizeProperty);
        AffectsRender<ArtworkView>(ArtworkProperty, ImageSizeProperty, ViewProperty);
    }

    public ArtworkView() => LayoutUpdated += OnLayoutUpdated;

    public ISvgArtwork? Artwork
    {
        get => GetValue(ArtworkProperty);
        set => SetValue(ArtworkProperty, value);
    }

    public FrameRate FrameRate
    {
        get => GetValue(FrameRateProperty);
        set => SetValue(FrameRateProperty, value);
    }

    /// <summary>The size of the image in screen pixels, or 0 to fill the control.</summary>
    public int ImageSize
    {
        get => GetValue(ImageSizeProperty);
        set => SetValue(ImageSizeProperty, value);
    }

    /// <summary>What to show of the artwork when it fills the control, or <see langword="null"/> for all of it without a margin.</summary>
    public CanvasView? View
    {
        get => GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (Artwork is not ISvgArtwork artwork || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        Frame frame = ImageSize > 0 ? FrameOfImage(artwork) : FrameOfView(artwork);
        if (frame != _drawnFrame)
            Draw(artwork, frame);

        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = frame.IsScaledUp ? BitmapInterpolationMode.LowQuality : BitmapInterpolationMode.None }))
            context.DrawImage(_bitmap!, frame.Target);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        _screenScale = ScreenScale.Of(this);
        return new Size(ImageSize / _screenScale, ImageSize / _screenScale);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ArtworkProperty || change.Property == FrameRateProperty)
            RestartAnimation();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        RestartAnimation();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _bitmap?.Dispose();
        _bitmap = null;
        _drawnFrame = null;
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (ScreenScale.Of(this) == _screenScale)
            return;

        InvalidateMeasure();
        InvalidateVisual();
    }

    private void RestartAnimation()
    {
        _timeline = Artwork?.LoopDuration is TimeSpan loopDuration ? AnimationTimeline.Create(loopDuration, FrameRate) : null;
        _frameIndex = 0;
        _drawnFrame = null;
        InvalidateVisual();
        if (_timeline is not null && !_isPlaying)
            RequestNextFrame();
    }

    private void RequestNextFrame()
    {
        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        _isPlaying = topLevel is not null;
        topLevel?.RequestAnimationFrame(ShowFrameAt);
    }

    private void ShowFrameAt(TimeSpan now)
    {
        _isPlaying = false;
        if (_timeline is null)
            return;

        int frameIndex = _timeline.IndexAt(now);
        if (frameIndex != _frameIndex && IsEffectivelyVisible)
        {
            _frameIndex = frameIndex;
            InvalidateVisual();
        }
        RequestNextFrame();
    }

    private Frame FrameOfImage(ISvgArtwork artwork)
    {
        double side = ImageSize / _screenScale;
        Point position = new(ToWholePixels((Bounds.Width - side) / 2), ToWholePixels((Bounds.Height - side) / 2));
        return new Frame(new PixelSize(ImageSize, ImageSize), SquareFit.Create(artwork.Bounds, ImageSize).Placement, _frameIndex, new Rect(position, new Size(side, side)), IsScaledUp: false);
    }

    private Frame FrameOfView(ISvgArtwork artwork)
    {
        double pixels = Bounds.Width * Bounds.Height * _screenScale * _screenScale;
        bool isScaledUp = _timeline is not null && pixels > MaximumAnimatedPixels;
        double scale = isScaledUp ? _screenScale * Math.Sqrt(MaximumAnimatedPixels / pixels) : _screenScale;
        PixelSize size = PixelSize.FromSize(Bounds.Size, scale);
        Rect canvas = View?.CanvasIn(Bounds.Size) ?? new Rect(Bounds.Size).CenterRect(new Rect(0, 0, Math.Min(Bounds.Width, Bounds.Height), Math.Min(Bounds.Width, Bounds.Height)));
        ArtworkPlacement placement = ArtworkPlacement.InSquare(artwork.Bounds, canvas.X * scale, canvas.Y * scale, canvas.Width * scale);
        return new Frame(size, placement, _frameIndex, new Rect(size.ToSize(scale)), isScaledUp);
    }

    private double ToWholePixels(double length) => Math.Round(length * _screenScale) / _screenScale;

    private void Draw(ISvgArtwork artwork, Frame frame)
    {
        if (_bitmap?.PixelSize != frame.Size)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(frame.Size, new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Premul);
        }

        using ILockedFramebuffer buffer = _bitmap.Lock();
        artwork.Draw(frame.Placement, frame.Size.Width, frame.Size.Height, _timeline?.TimeOf(frame.Index) ?? TimeSpan.Zero, buffer.Address, buffer.RowBytes);
        _drawnFrame = frame;
    }

    /// <summary>What the bitmap contains and where in the control it goes.</summary>
    private readonly record struct Frame(PixelSize Size, ArtworkPlacement Placement, int Index, Rect Target, bool IsScaledUp);
}
