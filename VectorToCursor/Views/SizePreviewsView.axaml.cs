using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;

namespace VectorToCursor.Views;

internal sealed partial class SizePreviewsView : UserControl
{
    public SizePreviewsView()
    {
        InitializeComponent();
        ActualThemeVariantChanged += (_, _) => FollowAppTheme();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FollowAppTheme();
    }

    private void FollowAppTheme() => (ActualThemeVariant == ThemeVariant.Dark ? DarkGroundOption : LightGroundOption).IsChecked = true;

    private void GroundOption_IsCheckedChanged(object? sender, RoutedEventArgs e) =>
        PreviewGround.RequestedThemeVariant = DarkGroundOption.IsChecked == true ? ThemeVariant.Dark : ThemeVariant.Light;
}
