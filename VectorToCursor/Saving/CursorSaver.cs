using VectorToCursor.Conversion;
using VectorToCursor.Domain;

namespace VectorToCursor.Saving;

internal sealed class CursorSaver(ICursorConverter converter) : ICursorSaver
{
    public async Task<SaveReport> SaveAsync(IReadOnlyList<SaveJob> jobs, OutputOptions options, ISaveTarget target, IProgress<SaveProgress> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(progress);

        List<string> saved = [];
        List<SaveFailure> failures = [];
        for (int index = 0; index < jobs.Count; index++)
        {
            SaveJob job = jobs[index];
            progress.Report(new SaveProgress(job.Source.Name, null, (double)index / jobs.Count));
            try
            {
                CursorFile cursor = await converter.ConvertAsync(job.Source, job.Hotspot, options, new JobProgress(progress, job.Source.Name, index, jobs.Count), cancellationToken);
                saved.Add(await target.WriteAsync(job.Source, cursor));
            }
            catch (Exception exception) when (exception is CursorConversionException or IOException or UnauthorizedAccessException)
            {
                failures.Add(new SaveFailure(job.Source.Name, exception.Message));
            }
        }
        await target.CompleteAsync();
        return new SaveReport(saved, failures);
    }

    private sealed class JobProgress(IProgress<SaveProgress> total, string svgName, int index, int jobCount) : IProgress<FrameProgress>
    {
        public void Report(FrameProgress value) =>
            total.Report(new SaveProgress(svgName, value, (index + (double)value.FinishedFrames / value.FrameCount) / jobCount));
    }
}
