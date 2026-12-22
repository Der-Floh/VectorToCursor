namespace VectorToCursor.Saving;

/// <summary>Tells files of the same name apart when they end up in one folder: "arrow.cur", "arrow (2).cur".</summary>
internal sealed class UniqueFileNames
{
    private readonly HashSet<string> _taken = new(StringComparer.OrdinalIgnoreCase);

    public string Reserve(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        string candidate = name;
        for (int number = 2; !_taken.Add(candidate); number++)
            candidate = $"{Path.GetFileNameWithoutExtension(name)} ({number}){Path.GetExtension(name)}";
        return candidate;
    }
}
