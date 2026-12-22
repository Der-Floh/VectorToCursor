using VectorToCursor.Conversion;
using VectorToCursor.Domain;
using VectorToCursor.Rendering;
using VectorToCursor.Saving;

namespace VectorToCursor.Tests.Saving;

public sealed class CursorSaverTests
{
    private readonly RecordingTarget _target = new();
    private readonly RecordedProgress<SaveProgress> _progress = new();

    [Fact]
    public async Task Save_WritesEveryCursorThenCompletes()
    {
        SaveReport report = await SaveAsync(new FakeConverter(), "a.svg", "b.svg");

        Assert.Equal(["a.cur", "b.cur", "complete"], _target.Calls);
        Assert.Equal(["saved a.cur", "saved b.cur"], report.SavedNames);
        Assert.Empty(report.Failures);
    }

    [Fact]
    public async Task Save_OneFileFails_ReportsItAndSavesTheOthers()
    {
        SaveReport report = await SaveAsync(new FakeConverter { UnusableSvg = "b.svg" }, "a.svg", "b.svg", "c.svg");

        Assert.Equal(["a.cur", "c.cur", "complete"], _target.Calls);
        Assert.Equal(new SaveFailure("b.svg", "Unusable on purpose."), Assert.Single(report.Failures));
    }

    [Fact]
    public async Task Save_CountsFramesTowardsAllFiles()
    {
        await SaveAsync(new FakeConverter { FrameCount = 2 }, "a.svg", "b.svg");

        SaveProgress[] expected =
        [
            new("a.svg", null, 0),
            new("a.svg", new FrameProgress(1, 2), 0.25),
            new("a.svg", new FrameProgress(2, 2), 0.5),
            new("b.svg", null, 0.5),
            new("b.svg", new FrameProgress(1, 2), 0.75),
            new("b.svg", new FrameProgress(2, 2), 1),
        ];
        Assert.Equal(expected, _progress.Values);
    }

    [Fact]
    public async Task Save_Canceled_DoesNotComplete()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new CursorSaver(new FakeConverter()).SaveAsync(JobsFor("a.svg"), OutputOptions.Default, _target, _progress, new CancellationToken(canceled: true)));

        Assert.Empty(_target.Calls);
    }

    private Task<SaveReport> SaveAsync(ICursorConverter converter, params string[] svgNames) =>
        new CursorSaver(converter).SaveAsync(JobsFor(svgNames), OutputOptions.Default, _target, _progress, TestContext.Current.CancellationToken);

    private static SaveJob[] JobsFor(params string[] svgNames) => [.. svgNames.Select(name => new SaveJob(new SvgSource(name, []), new SvgPoint(0, 0)))];

    private sealed class FakeConverter : ICursorConverter
    {
        public string? UnusableSvg { get; init; }

        public int FrameCount { get; init; }

        public Task<CursorFile> ConvertAsync(SvgSource source, SvgPoint hotspot, OutputOptions options, IProgress<FrameProgress>? progress = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (source.Name == UnusableSvg)
                throw new CursorConversionException("Unusable on purpose.");

            for (int frame = 1; frame <= FrameCount; frame++)
                progress?.Report(new FrameProgress(frame, FrameCount));
            return Task.FromResult(new CursorFile(Path.ChangeExtension(source.Name, ".cur"), []));
        }
    }

    private sealed class RecordingTarget : ISaveTarget
    {
        public List<string> Calls { get; } = [];

        public string? FolderPath => null;

        public Task<string> WriteAsync(SvgSource source, CursorFile cursor)
        {
            Calls.Add(cursor.Name);
            return Task.FromResult($"saved {cursor.Name}");
        }

        public Task CompleteAsync()
        {
            Calls.Add("complete");
            return Task.CompletedTask;
        }
    }
}
