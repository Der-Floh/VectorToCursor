using Avalonia.Platform.Storage;

namespace VectorToCursor.Services.Storage;

/// <summary>Lets the user pick files and folders; every picker returns nothing when they cancel.</summary>
internal interface IStorageService
{
    /// <summary>Opens the files at <paramref name="paths"/>, leaving out those that don't exist.</summary>
    Task<IReadOnlyList<IStorageFile>> GetFilesAsync(IEnumerable<string> paths);

    Task<IReadOnlyList<IStorageFile>> PickSvgFilesAsync();

    Task<IStorageFile?> PickCursorFileToSaveAsync(string suggestedName);

    Task<IStorageFile?> PickZipFileToSaveAsync(string suggestedName);

    Task<IStorageFolder?> PickFolderToSaveToAsync();
}
