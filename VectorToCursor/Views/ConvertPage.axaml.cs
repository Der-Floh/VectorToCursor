using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views;

internal sealed partial class ConvertPage : UserControl
{
    private const string DragOverClass = "dragOver";

    private readonly ConvertViewModel _viewModel;

    public ConvertPage(ConvertViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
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

    private void HotspotBox_LostFocus(object? sender, RoutedEventArgs e) => _viewModel.SelectedFile?.FinishTypingHotspot();

    private void Page_DragOver(object? sender, DragEventArgs e)
    {
        bool hasFiles = e.DataTransfer.Contains(DataFormat.File);
        e.DragEffects = hasFiles ? DragDropEffects.Copy : DragDropEffects.None;
        Classes.Set(DragOverClass, hasFiles);
    }

    private void Page_DragLeave(object? sender, DragEventArgs e) => Classes.Set(DragOverClass, false);

    private async void Page_Drop(object? sender, DragEventArgs e)
    {
        Classes.Set(DragOverClass, false);
        await _viewModel.AddAsync(e.DataTransfer.TryGetFiles() ?? []);
    }
}
