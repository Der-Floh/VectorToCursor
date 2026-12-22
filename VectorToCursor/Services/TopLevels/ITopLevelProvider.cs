using Avalonia.Controls;

namespace VectorToCursor.Services.TopLevels;

internal interface ITopLevelProvider
{
    void SetTopLevel(TopLevel topLevel);

    TopLevel GetTopLevel();
}
