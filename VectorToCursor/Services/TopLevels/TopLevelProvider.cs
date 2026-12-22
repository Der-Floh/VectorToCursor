using Avalonia.Controls;

namespace VectorToCursor.Services.TopLevels;

internal sealed class TopLevelProvider : ITopLevelProvider
{
    private TopLevel? _topLevel;

    public void SetTopLevel(TopLevel topLevel) => _topLevel = topLevel;

    public TopLevel GetTopLevel() => _topLevel ?? throw new InvalidOperationException("The main view must be attached to its window before the window can be used.");
}
