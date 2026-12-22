namespace VectorToCursor.Saving;

internal sealed record SaveReport(IReadOnlyList<string> SavedNames, IReadOnlyList<SaveFailure> Failures);
