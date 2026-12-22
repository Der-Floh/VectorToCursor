using CommunityToolkit.Mvvm.ComponentModel;
using VectorToCursor.Domain;

namespace VectorToCursor.ViewModels;

internal sealed partial class SizePreview(int size) : ObservableObject
{
    public int Size { get; } = size;

    public string SizeText { get; } = $"{size} px";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HotspotText))]
    public partial PixelHotspot? Hotspot { get; set; }

    public string HotspotText => Hotspot is PixelHotspot hotspot ? $"Hotspot {hotspot.X}, {hotspot.Y}" : "No hotspot yet";
}
