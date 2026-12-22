using VectorToCursor.Conversion;
using VectorToCursor.Rendering;

namespace VectorToCursor.Saving;

/// <summary>Where converted cursors go.</summary>
internal interface ISaveTarget
{
    /// <summary>The folder to show once everything is saved, or <see langword="null"/> where folders have no path, as in a browser.</summary>
    string? FolderPath { get; }

    /// <returns>The name of the file the cursor was written to.</returns>
    Task<string> WriteAsync(SvgSource source, CursorFile cursor);

    /// <summary>Called once after the last cursor, unless saving was canceled.</summary>
    Task CompleteAsync();
}
