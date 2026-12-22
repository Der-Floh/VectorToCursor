namespace VectorToCursor.Services.Updates;

internal interface IUpdateService
{
    bool IsSupported { get; }

    bool CanInstallUpdates { get; }

    Task CheckForUpdateAsync(bool reportWhenUpToDate = false, CancellationToken cancellationToken = default);
}
