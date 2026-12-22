using Avalonia.Platform.Storage;
using VectorToCursor.Services.TopLevels;

namespace VectorToCursor.Services.Storage;

internal sealed class StorageService(ITopLevelProvider topLevelProvider) : IStorageService
{
    private static readonly FilePickerFileType SvgFiles = new("SVG files")
    {
        Patterns = ["*.svg"],
        MimeTypes = ["image/svg+xml"],
        AppleUniformTypeIdentifiers = ["public.svg-image"],
    };

    private static readonly FilePickerFileType ZipFiles = new("ZIP archives")
    {
        Patterns = ["*.zip"],
        MimeTypes = ["application/zip"],
        AppleUniformTypeIdentifiers = ["public.zip-archive"],
    };

    private IStorageProvider Provider => topLevelProvider.GetTopLevel().StorageProvider;

    public async Task<IReadOnlyList<IStorageFile>> GetFilesAsync(IEnumerable<string> paths)
    {
        IStorageFile?[] files = await Task.WhenAll(paths.Select(path => Provider.TryGetFileFromPathAsync(Path.GetFullPath(path))));
        return [.. files.OfType<IStorageFile>()];
    }

    public Task<IReadOnlyList<IStorageFile>> PickSvgFilesAsync() => Provider.OpenFilePickerAsync(new FilePickerOpenOptions
    {
        Title = "Choose SVG files",
        AllowMultiple = true,
        FileTypeFilter = [SvgFiles],
        SuggestedFileType = SvgFiles,
    });

    public Task<IStorageFile?> PickCursorFileToSaveAsync(string suggestedName)
    {
        string extension = Path.GetExtension(suggestedName);
        FilePickerFileType cursorFiles = new("Windows cursors") { Patterns = [$"*{extension}"], MimeTypes = ["application/octet-stream"] };
        return PickFileToSaveAsync("Save the cursor", suggestedName, cursorFiles);
    }

    public Task<IStorageFile?> PickZipFileToSaveAsync(string suggestedName) => PickFileToSaveAsync("Save the cursors as a ZIP archive", suggestedName, ZipFiles);

    public async Task<IStorageFolder?> PickFolderToSaveToAsync()
    {
        IReadOnlyList<IStorageFolder> folders = await Provider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose a folder for the cursors", AllowMultiple = false });
        return folders.FirstOrDefault();
    }

    private Task<IStorageFile?> PickFileToSaveAsync(string title, string suggestedName, FilePickerFileType fileType) => Provider.SaveFilePickerAsync(new FilePickerSaveOptions
    {
        Title = title,
        SuggestedFileName = suggestedName,
        DefaultExtension = Path.GetExtension(suggestedName).TrimStart('.'),
        FileTypeChoices = [fileType],
        ShowOverwritePrompt = true,
    });
}
