using VectorToCursor.Conversion;

namespace VectorToCursor.Saving;

internal interface ICursorSaver
{
    /// <summary>Converts and saves the files one after another; one that fails is reported and doesn't stop the others.</summary>
    Task<SaveReport> SaveAsync(IReadOnlyList<SaveJob> jobs, OutputOptions options, ISaveTarget target, IProgress<SaveProgress> progress, CancellationToken cancellationToken);
}
