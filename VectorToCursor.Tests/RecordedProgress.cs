namespace VectorToCursor.Tests;

/// <summary>Keeps every report in order, unlike <see cref="Progress{T}"/>, which hands them to other threads.</summary>
internal sealed class RecordedProgress<T>(Action<T>? onReport = null) : IProgress<T>
{
    public List<T> Values { get; } = [];

    public void Report(T value)
    {
        Values.Add(value);
        onReport?.Invoke(value);
    }
}
