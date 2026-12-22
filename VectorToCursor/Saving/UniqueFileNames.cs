namespace VectorToCursor.Saving;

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
