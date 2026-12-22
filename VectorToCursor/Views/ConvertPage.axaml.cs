using Avalonia.Controls;
using Avalonia.Input;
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
    }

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
