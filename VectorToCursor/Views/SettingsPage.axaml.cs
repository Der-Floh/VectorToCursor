using Avalonia.Controls;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Views;

internal sealed partial class SettingsPage : UserControl
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
