using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;

namespace VectorToCursor.Conversion;

internal sealed class CursorConverter(ISvgLoader svgLoader, ICursorEncoder cursorEncoder, IAnimatedCursorEncoder animatedCursorEncoder) : ICursorConverter
{
    public Task<CursorFile> ConvertAsync(SvgSource source, SvgPoint hotspot, OutputOptions options, IProgress<FrameProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);

        return BackgroundWork.RunAsync(() => ConvertStepwiseAsync(source, hotspot, options, progress, cancellationToken), cancellationToken);
    }

    private async Task<CursorFile> ConvertStepwiseAsync(SvgSource source, SvgPoint hotspot, OutputOptions options, IProgress<FrameProgress>? progress, CancellationToken cancellationToken)
    {
        await BackgroundWork.PauseBetweenStepsAsync(cancellationToken);
        using ISvgArtwork artwork = svgLoader.Load(source);
        artwork.Bounds.EnsureSquareContains(hotspot);
        List<SquareFit> fits = [.. options.Sizes.Values.Select(size => SquareFit.Create(artwork.Bounds, size))];
        FrameEncoder encoder = new(cursorEncoder, [.. fits.Select(fit => fit.MapHotspot(hotspot))], options.Bleed, options.FormatFor(isAnimated: artwork.LoopDuration is not null));

        byte[] content = artwork.LoopDuration is TimeSpan loopDuration
            ? animatedCursorEncoder.Encode(await SampleAnimationAsync(artwork, fits, encoder, AnimationTimeline.Create(loopDuration, options.FrameRate), progress, cancellationToken))
            : encoder.Encode(ArtworkSnapshot.Take(artwork, fits, TimeSpan.Zero));
        return new CursorFile(CursorFileKind.FileNameFor(source.Name, isAnimated: artwork.LoopDuration is not null), content);
    }

    // A frame that looks exactly like the previous one reuses its bytes and skips the costly bleeding and encoding. Every new
    // frame is checked as soon as it is encoded, so a frame Windows would refuse fails before the rest are rendered.
    private static async Task<AnimationSequence> SampleAnimationAsync(ISvgArtwork artwork, IReadOnlyList<SquareFit> fits, FrameEncoder encoder, AnimationTimeline timeline, IProgress<FrameProgress>? progress, CancellationToken cancellationToken)
    {
        AnimationSequence sequence = new();
        ArtworkSnapshot? previous = null;
        byte[] frame = [];
        for (int index = 0; index < timeline.FrameCount; index++)
        {
            await BackgroundWork.PauseBetweenStepsAsync(cancellationToken);
            ArtworkSnapshot current = ArtworkSnapshot.Take(artwork, fits, timeline.TimeOf(index));
            if (previous is null || !current.HasSamePixelsAs(previous))
            {
                frame = encoder.Encode(current);
                AniFrameLimit.EnsureFits(frame, index, encoder.Format);
            }
            sequence.Add(frame, timeline.FrameRate.Jiffies);
            previous = current;
            progress?.Report(new FrameProgress(index + 1, timeline.FrameCount));
        }
        return sequence;
    }

    /// <summary>Turns snapshots into complete .cur files with the same hotspots; the snapshots themselves stay unchanged.</summary>
    private sealed class FrameEncoder(ICursorEncoder cursorEncoder, IReadOnlyList<PixelHotspot> hotspots, BleedPercentage bleed, CursorImageFormat format)
    {
        public CursorImageFormat Format { get; } = format;

        public byte[] Encode(ArtworkSnapshot snapshot) =>
            cursorEncoder.Encode([.. snapshot.Images.Select((image, index) => new CursorFrame(WithBleed(image), hotspots[index]))], Format);

        private SquareImage WithBleed(SquareImage image)
        {
            SquareImage bled = image.Clone();
            ColorBleed.Apply(bled, bleed.BandWidthFor(bled.Size));
            return bled;
        }
    }
}
