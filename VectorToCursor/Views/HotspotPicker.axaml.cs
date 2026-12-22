using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using VectorToCursor.Domain;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views;

/// <summary>Sets the hotspot of a cursor on its artwork, which fills the available space and can be zoomed in on, or by typing it.</summary>
internal sealed partial class HotspotPicker : UserControl
{
    public static readonly StyledProperty<FrameRate> FrameRateProperty = AvaloniaProperty.Register<HotspotPicker, FrameRate>(nameof(FrameRate), FrameRate.Default);

    public HotspotPicker() => InitializeComponent();

    public FrameRate FrameRate
    {
        get => GetValue(FrameRateProperty);
        set => SetValue(FrameRateProperty, value);
    }

    private void HotspotBox_LostFocus(object? sender, RoutedEventArgs e) => (DataContext as CursorFileViewModel)?.FinishTypingHotspot();

    private void ZoomIn_Click(object? sender, RoutedEventArgs e) => Canvas.ZoomIn();

    private void ZoomOut_Click(object? sender, RoutedEventArgs e) => Canvas.ZoomOut();

    private void ShowWhole_Click(object? sender, RoutedEventArgs e) => Canvas.ShowWhole();
}
