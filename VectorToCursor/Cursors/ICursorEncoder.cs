using VectorToCursor.Domain;

namespace VectorToCursor.Cursors;

/// <summary>Writes cursor images in the Windows cursor (.cur) format.</summary>
internal interface ICursorEncoder
{
    /// <param name="frames">The images in the order they are stored in the cursor; at least one.</param>
    /// <param name="format">How the images are stored.</param>
    /// <returns>A complete .cur file.</returns>
    byte[] Encode(IReadOnlyList<CursorFrame> frames, CursorImageFormat format);
}
