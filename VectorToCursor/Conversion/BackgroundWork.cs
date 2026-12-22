namespace VectorToCursor.Conversion;

/// <summary>
/// Keeps the UI responsive during long work: on a thread of its own where there are threads, and otherwise, in the browser,
/// by handing control back to the page between the steps of the work.
/// </summary>
internal static class BackgroundWork
{
    private static readonly TimeSpan BrowserPause = TimeSpan.FromMilliseconds(1);

    public static Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        return OperatingSystem.IsBrowser() ? work() : Task.Run(work, cancellationToken);
    }

    public static Task PauseBetweenStepsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return OperatingSystem.IsBrowser() ? Task.Delay(BrowserPause, cancellationToken) : Task.CompletedTask;
    }
}
