using CommunityToolkit.Mvvm.ComponentModel;
using VectorToCursor.Domain;

namespace VectorToCursor.ViewModels;

/// <summary>One size of the selected cursor and the pixel its hotspot falls on.</summary>
internal sealed partial class SizePreview(int size) : ObservableObject
{
    private const string UnsetText = "–";

    public int Size { get; } = size;

    public string SizeText { get; } = $"{size} px";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HotspotText))]
    public partial PixelHotspot? Hotspot { get; set; }

    public string HotspotText => Hotspot is PixelHotspot hotspot ? $"{hotspot.X}, {hotspot.Y}" : UnsetText;
}
