using CommunityToolkit.Mvvm.ComponentModel;

namespace VectorToCursor.ViewModels;

/// <summary>A cursor size that can be switched on and off.</summary>
internal sealed partial class SizeChoice(int size, bool isSelected, Action<SizeChoice> onToggled) : ObservableObject
{
    public int Size { get; } = size;

    public string Label { get; } = $"{size} pixels";

    [ObservableProperty]
    public partial bool IsSelected { get; set; } = isSelected;

    partial void OnIsSelectedChanged(bool value) => onToggled(this);
}
