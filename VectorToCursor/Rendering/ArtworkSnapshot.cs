using VectorToCursor.Domain;

namespace VectorToCursor.Rendering;

/// <summary>The artwork rendered at one moment, one image per fit and in their order.</summary>
internal sealed class ArtworkSnapshot
{
    private ArtworkSnapshot(IReadOnlyList<SquareImage> images) => Images = images;

    public IReadOnlyList<SquareImage> Images { get; }

    public static ArtworkSnapshot Take(ISvgArtwork artwork, IReadOnlyList<SquareFit> fits, TimeSpan time)
    {
        ArgumentNullException.ThrowIfNull(artwork);
        ArgumentNullException.ThrowIfNull(fits);

        return new ArtworkSnapshot([.. fits.Select(fit => artwork.Render(fit, time))]);
    }

    /// <summary>Whether both snapshots hold images of the same sizes that match pixel for pixel.</summary>
    public bool HasSamePixelsAs(ArtworkSnapshot other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Images.Count == other.Images.Count && Images.Zip(other.Images).All(pair => pair.First.HasSamePixelsAs(pair.Second));
    }
}
