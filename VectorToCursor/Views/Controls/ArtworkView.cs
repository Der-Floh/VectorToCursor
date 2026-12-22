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
    // Larger views scale this up instead of rendering more pixels for every frame of an animation.
    private const int MaximumRenderedSize = 1024;

    public static readonly StyledProperty<ISvgArtwork?> ArtworkProperty = AvaloniaProperty.Register<ArtworkView, ISvgArtwork?>(nameof(Artwork));

    public static readonly StyledProperty<FrameRate> FrameRateProperty = AvaloniaProperty.Register<ArtworkView, FrameRate>(nameof(FrameRate), FrameRate.Default);

    public static readonly StyledProperty<int> ImageSizeProperty = AvaloniaProperty.Register<ArtworkView, int>(nameof(ImageSize));

    private WriteableBitmap? _bitmap;
    private AnimationTimeline? _timeline;
    private int _frameIndex;
    private double _screenScale = 1;
    private bool _isOutdated = true;
    private bool _isPlaying;

    static ArtworkView()
    {
        AffectsMeasure<ArtworkView>(ImageSizeProperty);
        AffectsRender<ArtworkView>(ArtworkProperty, ImageSizeProperty);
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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        int size = ImageSize > 0 ? ImageSize : Math.Min(MaximumRenderedSize, (int)Math.Round(Math.Min(Bounds.Width, Bounds.Height) * _screenScale));
        if (Artwork is not ISvgArtwork artwork || size <= 0)
            return;

        if (_isOutdated || _bitmap?.PixelSize.Width != size)
            DrawFrame(artwork, size);

        double side = ImageSize > 0 ? ImageSize / _screenScale : Math.Min(Bounds.Width, Bounds.Height);
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = size == MaximumRenderedSize ? BitmapInterpolationMode.HighQuality : BitmapInterpolationMode.None }))
            context.DrawImage(_bitmap!, new Rect((Bounds.Width - side) / 2, (Bounds.Height - side) / 2, side, side));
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
        _isOutdated = true;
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
            _isOutdated = true;
            InvalidateVisual();
        }
        RequestNextFrame();
    }

    private void DrawFrame(ISvgArtwork artwork, int size)
    {
        if (_bitmap?.PixelSize.Width != size)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Premul);
        }

        using ILockedFramebuffer buffer = _bitmap.Lock();
        artwork.Draw(SquareFit.Create(artwork.Bounds, size), _timeline?.TimeOf(_frameIndex) ?? TimeSpan.Zero, buffer.Address, buffer.RowBytes);
        _isOutdated = false;
    }
}
