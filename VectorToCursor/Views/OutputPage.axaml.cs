using Avalonia.Controls;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views;

internal sealed partial class OutputPage : UserControl
{
    public OutputPage(OutputViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
