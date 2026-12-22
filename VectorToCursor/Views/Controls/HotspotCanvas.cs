using System.ComponentModel;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using VectorToCursor.Domain;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views.Controls;

/// <summary>The layer over the artwork that shows its hotspot, moves it with the pointer or the arrow keys, and zooms in on it.</summary>
internal sealed class HotspotCanvas : Control
{
    private const double SnapDistance = 10;
    private const double RoundingTolerance = 4;
    private const double WheelZoomFactor = 1.4142135623730951;
    private const double LevelTolerance = 0.01;
    private const double AnchorSize = 9;
    private const double AnchorThickness = 2;
    private const double MarkerRadius = 9;
    private const double MarkerThickness = 2;
    private const double MarkerOutlineThickness = 4;
    private const double CrosshairThickness = 1;

    private static readonly Cursor PanningCursor = new(StandardCursorType.SizeAll);

    public static readonly StyledProperty<CursorFileViewModel?> FileProperty = AvaloniaProperty.Register<HotspotCanvas, CursorFileViewModel?>(nameof(File));

    public static readonly StyledProperty<CanvasView> ViewProperty = AvaloniaProperty.Register<HotspotCanvas, CanvasView>(nameof(View), CanvasView.Whole);

    public static readonly StyledProperty<IBrush?> AnchorBrushProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(AnchorBrush));

    public static readonly StyledProperty<IBrush?> AnchorFillProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(AnchorFill));

    public static readonly StyledProperty<IBrush?> MarkerBrushProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(MarkerBrush));

    public static readonly StyledProperty<IBrush?> MarkerOutlineProperty = AvaloniaProperty.Register<HotspotCanvas, IBrush?>(nameof(MarkerOutline));

    private readonly Dictionary<IPointer, Point> _touches = [];
    private SvgPoint? _hotspotBeforeTouch;
    private Point? _panningFrom;
    private bool _isPinching;
    private bool _isFollowingPointer;

    static HotspotCanvas()
    {
        FocusableProperty.OverrideDefaultValue<HotspotCanvas>(true);
        AffectsRender<HotspotCanvas>(FileProperty, ViewProperty, AnchorBrushProperty, AnchorFillProperty, MarkerBrushProperty, MarkerOutlineProperty);
    }

    public CursorFileViewModel? File
    {
        get => GetValue(FileProperty);
        set => SetValue(FileProperty, value);
    }

    /// <summary>What is visible of the artwork; the layers below the canvas have to show the same.</summary>
    public CanvasView View
    {
        get => GetValue(ViewProperty);
        set => SetValue(ViewProperty, value);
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

    private Rect Canvas => View.CanvasIn(Bounds.Size);

    /// <summary>Zooms in to the next of 200%, 400%, 800% and so on.</summary>
    public void ZoomIn() => ZoomTo(Math.Pow(2, Math.Floor(Math.Log2(View.Zoom) + LevelTolerance) + 1), ZoomTarget());

    public void ZoomOut() => ZoomTo(Math.Pow(2, Math.Ceiling(Math.Log2(View.Zoom) - LevelTolerance) - 1), ZoomTarget());

    public void ShowWhole() => View = CanvasView.Whole;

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
        ShowWhole();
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
        // Otherwise a drag on a touch screen would scroll the page.
        e.PreventGestureRecognition();
        e.Pointer.Capture(this);
        e.Handled = true;

        PointerPointProperties properties = e.GetCurrentPoint(this).Properties;
        if (e.Pointer.Type == PointerType.Touch)
            BeginTouch(e);
        else if (properties.IsLeftButtonPressed)
            PickHotspot(e);
        else if (properties.IsRightButtonPressed || properties.IsMiddleButtonPressed)
            BeginPanning(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.Pointer.Captured != this)
            return;

        if (_panningFrom is Point from)
            Pan(from, e.GetPosition(this));
        else if (_isPinching)
            ZoomWithTouches(e);
        else if (e.Pointer.Type == PointerType.Touch || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            PickHotspot(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _panningFrom = null;
        ClearValue(CursorProperty);
        _touches.Remove(e.Pointer);
        _isPinching &= _touches.Count > 0;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.Y == 0 || (IsWheelNeededForScrolling() && !e.KeyModifiers.HasFlag(KeyModifiers.Control)))
            return;

        ZoomTo(View.Zoom * Math.Pow(WheelZoomFactor, e.Delta.Y), e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Left:
                MoveHotspot(-1, 0, e.KeyModifiers);
                break;
            case Key.Right:
                MoveHotspot(1, 0, e.KeyModifiers);
                break;
            case Key.Up:
                MoveHotspot(0, -1, e.KeyModifiers);
                break;
            case Key.Down:
                MoveHotspot(0, 1, e.KeyModifiers);
                break;
            case Key.OemPlus or Key.Add:
                ZoomIn();
                break;
            case Key.OemMinus or Key.Subtract:
                ZoomOut();
                break;
            case Key.D0 or Key.NumPad0:
                ShowWhole();
                break;
            default:
                e.Handled = false;
                break;
        }
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CursorFileViewModel.Hotspot))
            return;

        if (!_isFollowingPointer && File?.Hotspot is SvgPoint hotspot)
            View = View.Reveal(ToLayout(hotspot), Bounds.Size);
        InvalidateVisual();
    }

    private void PickHotspot(PointerEventArgs e)
    {
        Point position = e.GetPosition(this);
        Rect canvas = Canvas;
        double x = (Math.Clamp(position.X, 0, Bounds.Width) - canvas.X) / canvas.Width;
        double y = (Math.Clamp(position.Y, 0, Bounds.Height) - canvas.Y) / canvas.Height;
        ChangeUnderPointer(() => File?.PickHotspot(x, y, SnapDistance / canvas.Width, RoundingTolerance / canvas.Width));
    }

    // Moving the canvas to reveal the hotspot would pull it away under the pointer.
    private void ChangeUnderPointer(Action change)
    {
        _isFollowingPointer = true;
        change();
        _isFollowingPointer = false;
    }

    private void MoveHotspot(int columns, int rows, KeyModifiers modifiers)
    {
        int cellsPerSide = HotspotGrid.CellsPerSide(Canvas.Width);
        File?.MoveHotspot(columns, rows, modifiers.HasFlag(KeyModifiers.Shift) ? cellsPerSide * 10 : cellsPerSide);
    }

    // The first finger already set the hotspot when the second one shows that both are meant for zooming.
    private void BeginTouch(PointerPressedEventArgs e)
    {
        _touches[e.Pointer] = e.GetPosition(this);
        if (_touches.Count == 1)
        {
            _hotspotBeforeTouch = File?.Hotspot;
            PickHotspot(e);
        }
        else if (!_isPinching)
        {
            _isPinching = true;
            ChangeUnderPointer(() => File?.Hotspot = _hotspotBeforeTouch);
        }
    }

    private void ZoomWithTouches(PointerEventArgs e)
    {
        if (_touches.Count != 2 || !_touches.ContainsKey(e.Pointer))
            return;

        (Point previousCenter, double previousDistance) = DescribeTouches();
        _touches[e.Pointer] = e.GetPosition(this);
        (Point center, double distance) = DescribeTouches();
        if (previousDistance > 0)
            View = View.ZoomTo(View.Zoom * distance / previousDistance, previousCenter, Bounds.Size).MoveBy(center - previousCenter, Bounds.Size);
    }

    private (Point Center, double Distance) DescribeTouches()
    {
        (Point first, Point second) = (_touches.Values.First(), _touches.Values.Last());
        return ((first + second) / 2, Point.Distance(first, second));
    }

    private void BeginPanning(PointerEventArgs e)
    {
        _panningFrom = e.GetPosition(this);
        Cursor = PanningCursor;
    }

    private void Pan(Point from, Point to)
    {
        View = View.MoveBy(to - from, Bounds.Size);
        _panningFrom = to;
    }

    private void ZoomTo(double zoom, Point fixedPoint) => View = View.ZoomTo(zoom, fixedPoint, Bounds.Size);

    private Point ZoomTarget()
    {
        Rect visible = new(Bounds.Size);
        return File?.Hotspot is SvgPoint hotspot && visible.Contains(ToLayout(hotspot)) ? ToLayout(hotspot) : visible.Center;
    }

    private bool IsWheelNeededForScrolling() => this.GetVisualAncestors().OfType<ScrollViewer>().Any(scroller => scroller.ScrollBarMaximum.Y > 0);

    private void DrawHotspot(DrawingContext context, Point center)
    {
        Pen crosshairPen = new(MarkerBrush, CrosshairThickness);
        Rect canvas = Canvas;
        context.DrawLine(crosshairPen, new Point(center.X, canvas.Top), new Point(center.X, canvas.Bottom));
        context.DrawLine(crosshairPen, new Point(canvas.Left, center.Y), new Point(canvas.Right, center.Y));
        context.DrawEllipse(null, new Pen(MarkerOutline, MarkerOutlineThickness), center, MarkerRadius, MarkerRadius);
        context.DrawEllipse(null, new Pen(MarkerBrush, MarkerThickness), center, MarkerRadius, MarkerRadius);
    }

    private Point ToLayout(SvgPoint point)
    {
        (double x, double y) = File!.ToCanvas(point);
        Rect canvas = Canvas;
        return new Point(canvas.X + x * canvas.Width, canvas.Y + y * canvas.Height);
    }
}
