namespace VectorToCursor;

/// <param name="HasLocalFiles">Whether files have a path, so that cursors can be written next to them and their folder can be opened.</param>
/// <param name="CanPickFolders">Whether the user can choose a folder to write to.</param>
internal sealed record PlatformFeatures(bool HasLocalFiles, bool CanPickFolders);
