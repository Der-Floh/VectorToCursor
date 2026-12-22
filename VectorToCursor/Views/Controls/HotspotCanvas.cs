using System.ComponentModel;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VectorToCursor.Domain;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views.Controls;

/// <summary>The layer over the artwork that shows its hotspot and moves it with the pointer or the arrow keys.</summary>
internal sealed class HotspotCanvas : Control
{
    private const double SnapDistance = 10;
    private const double AnchorSize = 9;
    private const double AnchorThickness = 2;
    private const double MarkerRadius = 9;
    private const double MarkerThickness = 2;
    private const double MarkerOutlineThickness = 4;
    private const double CrosshairThickness = 1;

    public static readonly StyledProperty<CursorFileViewModel?> FileProperty = AvaloniaProperty.Register<HotspotCanvas, CursorFileViewModel?>(nameof(File));

    public static readonly StyledProperty<IBrush?> AnchorBrushProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(AnchorBrush));

    public static readonly StyledProperty<IBrush?> AnchorFillProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(AnchorFill));

    public static readonly StyledProperty<IBrush?> MarkerBrushProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(MarkerBrush));

    public static readonly StyledProperty<IBrush?> MarkerOutlineProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(MarkerOutline));

    static HotspotCanvas()
    {
        FocusableProperty.OverrideDefaultValue<HotspotCanvas>(true);
        AffectsRender<HotspotCanvas>(FileProperty, AnchorBrushProperty, AnchorFillProperty, MarkerBrushProperty, MarkerOutlineProperty);
    }

    public CursorFileViewModel? File
    {
        get => GetValue(FileProperty);
        set => SetValue(FileProperty, value);
    }

    public IBrush? AnchorBrush
    {
        get => GetValue(AnchorBrushProperty);
        set => SetValue(AnchorBrushProperty, value);
    }

    public IBrush? AnchorFill
    {
        get => GetValue(AnchorFillProperty);
        set => SetValue(AnchorFillProperty, value);
    }

    public IBrush? MarkerBrush
    {
        get => GetValue(MarkerBrushProperty);
        set => SetValue(MarkerBrushProperty, value);
    }

    public IBrush? MarkerOutline
    {
        get => GetValue(MarkerOutlineProperty);
        set => SetValue(MarkerOutlineProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Without a background, the pointer would only be noticed on the lines.
        context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));
        if (File is null)
            return;

        Pen anchorPen = new(AnchorBrush, AnchorThickness);
        foreach (SvgPoint anchor in File.Anchors)
        {
            Point center = ToLayout(anchor);
            double side = AnchorSize - AnchorThickness;
            context.DrawRectangle(AnchorFill, anchorPen, new Rect(center.X - side / 2, center.Y - side / 2, side, side));
        }
        if (File.Hotspot is SvgPoint hotspot)
            DrawHotspot(context, ToLayout(hotspot));
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != FileProperty)
            return;

        (CursorFileViewModel? previous, CursorFileViewModel? current) = change.GetOldAndNewValue<CursorFileViewModel?>();
        previous?.PropertyChanged -= OnFilePropertyChanged;
        current?.PropertyChanged += OnFilePropertyChanged;
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        // Otherwise the page scrolls the canvas into view, which moves the artwork away under the pointer.
        if (e.NavigationMethod == NavigationMethod.Pointer)
            e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        // Otherwise a drag on a touch screen would scroll the page.
        e.PreventGestureRecognition();
        e.Pointer.Capture(this);
        PickHotspot(e);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured == this)
            PickHotspot(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        (int columns, int rows) = e.Key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => (0, 0),
        };
        if (columns == 0 && rows == 0)
            return;

        File?.MoveHotspot(columns, rows, fine: e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        e.Handled = true;
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CursorFileViewModel.Hotspot))
            InvalidateVisual();
    }

    private void PickHotspot(PointerEventArgs e)
    {
        Point position = e.GetPosition(this);
        File?.PickHotspot(position.X / Bounds.Width, position.Y / Bounds.Height, SnapDistance / Bounds.Width);
    }

    private void DrawHotspot(DrawingContext context, Point center)
    {
        Pen crosshairPen = new(MarkerBrush, CrosshairThickness);
        context.DrawLine(crosshairPen, new Point(center.X, 0), new Point(center.X, Bounds.Height));
        context.DrawLine(crosshairPen, new Point(0, center.Y), new Point(Bounds.Width, center.Y));
        context.DrawEllipse(null, new Pen(MarkerOutline, MarkerOutlineThickness), center, MarkerRadius, MarkerRadius);
        context.DrawEllipse(null, new Pen(MarkerBrush, MarkerThickness), center, MarkerRadius, MarkerRadius);
    }

    private Point ToLayout(SvgPoint point)
    {
        (double x, double y) = File!.ToCanvas(point);
        return new Point(x * Bounds.Width, y * Bounds.Height);
    }
}
