using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;
using VectorToCursor.ViewModels;
using VectorToCursor.Views.Controls;

namespace VectorToCursor.Views;

/// <summary>Shows one size of a cursor, which becomes the pointer while the mouse is over it.</summary>
internal sealed partial class SizePreviewView : UserControl
{
    public static readonly StyledProperty<ISvgArtwork?> ArtworkProperty = AvaloniaProperty.Register<SizePreviewView, ISvgArtwork?>(nameof(Artwork));

    public static readonly StyledProperty<FrameRate> FrameRateProperty = AvaloniaProperty.Register<SizePreviewView, FrameRate>(nameof(FrameRate), FrameRate.Default);

    private readonly TranslateTransform _pointerPosition = new();
    private readonly ArtworkView _pointer;

    public SizePreviewView()
    {
        InitializeComponent();
        _pointer = new ArtworkView { IsHitTestVisible = false, RenderTransform = _pointerPosition };
    }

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

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        if (DataContext is not SizePreview { Hotspot: not null } preview || e.Pointer.Type == PointerType.Touch || OverlayLayer.GetOverlayLayer(this) is not OverlayLayer overlay)
            return;

        _pointer.ImageSize = preview.Size;
        _pointer.Artwork = Artwork;
        _pointer.FrameRate = FrameRate;
        MovePointer(e);
        overlay.Children.Add(_pointer);
        Cursor = new Cursor(StandardCursorType.None);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        MovePointer(e);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        HidePointer();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        HidePointer();
    }

    private void MovePointer(PointerEventArgs e)
    {
        if (DataContext is not SizePreview { Hotspot: PixelHotspot hotspot } || TopLevel.GetTopLevel(this) is not TopLevel topLevel)
            return;

        Point position = e.GetPosition(topLevel);
        _pointerPosition.X = (Math.Round(position.X * topLevel.RenderScaling) - hotspot.X) / topLevel.RenderScaling;
        _pointerPosition.Y = (Math.Round(position.Y * topLevel.RenderScaling) - hotspot.Y) / topLevel.RenderScaling;
    }

    private void HidePointer()
    {
        (_pointer.Parent as Panel)?.Children.Remove(_pointer);
        _pointer.Artwork = null;
        Cursor = Cursor.Default;
    }
}
