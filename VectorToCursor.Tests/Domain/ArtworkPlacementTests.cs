using VectorToCursor.Domain;

namespace VectorToCursor.Tests.Domain;

public sealed class ArtworkPlacementTests
{
    [Fact]
    public void InSquare_TallArtwork_IsCenteredInTheSquareAroundIt()
    {
        ArtworkPlacement placement = ArtworkPlacement.InSquare(new ArtworkBounds(5, 0, 16, 32), left: -100, top: 20, side: 320);

        Assert.Equal(new ArtworkPlacement(Scale: 10, OffsetX: -20, OffsetY: 20), placement);
    }

    [Fact]
    public void InSquare_SizeOfACursorImage_MatchesItsFit()
    {
        ArtworkBounds bounds = new(-16, -16, 32, 32);

        Assert.Equal(SquareFit.Create(bounds, 48).Placement, ArtworkPlacement.InSquare(bounds, 0, 0, 48));
    }
}
