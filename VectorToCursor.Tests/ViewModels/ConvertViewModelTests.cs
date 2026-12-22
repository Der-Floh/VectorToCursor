using System.IO.Compression;
using VectorToCursor.Domain;
using VectorToCursor.Services.Navigation;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;
using VectorToCursor.Tests.App;
using VectorToCursor.Tests.Cursors;
using VectorToCursor.ViewModels;

namespace VectorToCursor.Tests.ViewModels;

public sealed class ConvertViewModelTests(HeadlessApp app) : IDisposable
{
    private const string StaticSvg = "left-half.svg";
    private const string AnimatedSvg = "css-blink.svg";
    private const string UnusableSvg = "root-transform.svg";

    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public Task Add_SvgFiles_ListsThemAndSelectsTheFirstOne() => RunAsync(async (window, viewModel) =>
    {
        window.Get<FakeStorageService>().PickedSvgPaths = [Copy(StaticSvg), Copy(AnimatedSvg)];

        await viewModel.ChooseFilesCommand.ExecuteAsync(null);

        Assert.Equal([StaticSvg, AnimatedSvg], viewModel.Files.Select(file => file.Name));
        Assert.Same(viewModel.Files[0], viewModel.SelectedFile);
        Assert.Equal("2 cursors · 6 sizes · 2 still need a hotspot", viewModel.Summary);
    });

    [Fact]
    public Task Add_OtherFiles_SkipsThemAndSaysSo() => RunAsync(async (window, viewModel) =>
    {
        string textFile = _directory.PathOf("notes.txt");
        await File.WriteAllTextAsync(textFile, "Not an SVG", TestContext.Current.CancellationToken);

        await viewModel.AddAsync([textFile, Copy(StaticSvg), _directory.PathOf("missing.svg")]);

        Assert.Equal(StaticSvg, Assert.Single(viewModel.Files).Name);
        Assert.Contains("notes.txt", Assert.Single(window.Get<INotificationService>().Notifications).Message);
    });

    [Fact]
    public Task Add_UnusableSvg_ListsItWithItsProblem() => RunAsync(async (_, viewModel) =>
    {
        await viewModel.AddAsync([Copy(UnusableSvg)]);

        CursorFileViewModel file = Assert.Single(viewModel.Files);
        Assert.Contains("transform", file.Problem);
        Assert.False(viewModel.SaveSelectedCommand.CanExecute(null));
        Assert.False(viewModel.HasUsableFiles);
        Assert.Equal("0 cursors · 6 sizes · 1 file can't be converted", viewModel.Summary);
    });

    [Fact]
    public Task Add_ListedFileAgain_ReloadsItAndKeepsItsHotspot() => RunAsync(async (_, viewModel) =>
    {
        string path = Copy(StaticSvg);
        await viewModel.AddAsync([path]);
        viewModel.SelectedFile!.Hotspot = new SvgPoint(3, 2);
        File.Copy(TestFiles.PathOf(AnimatedSvg), path, overwrite: true);

        await viewModel.AddAsync([path]);

        CursorFileViewModel file = Assert.Single(viewModel.Files);
        Assert.Same(file, viewModel.SelectedFile);
        Assert.True(file.IsAnimated);
        Assert.Equal(new SvgPoint(3, 2), file.Hotspot);
    });

    [Fact]
    public Task Remove_SelectedFile_SelectsItsNeighbor() => RunAsync(async (_, viewModel) =>
    {
        await viewModel.AddAsync([Copy(StaticSvg), Copy(AnimatedSvg)]);
        CursorFileViewModel second = viewModel.Files[1];

        viewModel.RemoveCommand.Execute(viewModel.Files[0]);
        Assert.Same(second, viewModel.SelectedFile);

        viewModel.RemoveCommand.Execute(second);
        Assert.Null(viewModel.SelectedFile);
        Assert.True(viewModel.IsEmpty);
    });

    [Fact]
    public Task Save_WithAMissingHotspot_ShowsThatFileAndSavesNothing() => RunAsync(async (window, viewModel) =>
    {
        window.Get<INavigationService>().Navigate(AppPage.Preview);
        IReadOnlyCollection<AppNotification> notifications = window.Get<INotificationService>().Notifications;
        await viewModel.AddAsync([Copy(StaticSvg), Copy(AnimatedSvg)]);
        viewModel.Files[0].Hotspot = new SvgPoint(3, 2);

        await viewModel.SaveNextToSvgFilesCommand.ExecuteAsync(null);

        Assert.Same(viewModel.Files[1], viewModel.SelectedFile);
        Assert.Equal(AppPage.Convert, window.Get<INavigationService>().CurrentPage);
        Assert.Equal("css-blink.svg needs a hotspot", Assert.Single(notifications).Title);
        Assert.Empty(Directory.GetFiles(_directory.FullPath, "*.cur"));

        viewModel.SelectedFile!.Hotspot = new SvgPoint(3, 2);
        Assert.Empty(notifications);
    });

    [Fact]
    public Task SaveNextToSvgFiles_WritesEveryUsableFile() => RunAsync(async (window, viewModel) =>
    {
        await viewModel.AddAsync([Copy(StaticSvg), Copy(UnusableSvg), Copy(AnimatedSvg)]);
        SetHotspots(viewModel, new SvgPoint(3, 2));

        await viewModel.SaveNextToSvgFilesCommand.ExecuteAsync(null);

        Assert.Equal(new PixelHotspot(3, 2), CurFile.Parse(File.ReadAllBytes(_directory.PathOf("left-half.cur"))).Images[0].Hotspot);
        Assert.Equal(6, AniFile.Parse(File.ReadAllBytes(_directory.PathOf("css-blink.ani"))).Frames.Count);
        AppNotification notification = Assert.Single(window.Get<INotificationService>().Notifications);
        Assert.Equal("2 cursors saved", notification.Title);

        notification.ActionCommand!.Execute(null);
        Assert.Equal(_directory.FullPath, Assert.Single(window.Get<FakeLauncherService>().OpenedFolders));
    });

    [Fact]
    public Task SaveToFolder_FilesOfTheSameName_KeepsBoth() => RunAsync(async (window, viewModel) =>
    {
        await AddTwoFilesOfTheSameNameAsync(viewModel);
        string output = Directory.CreateDirectory(_directory.PathOf("output")).FullName;
        window.Get<FakeStorageService>().PickedSavePath = output;

        await viewModel.SaveToFolderCommand.ExecuteAsync(null);

        Assert.Equal(["left-half (2).cur", "left-half.cur"], Directory.GetFiles(output).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Contains("left-half (2).cur", Assert.Single(window.Get<INotificationService>().Notifications).Message);
    });

    [Fact]
    public Task SaveAsZip_StoresEveryCursorUnderItsOwnName() => RunAsync(async (window, viewModel) =>
    {
        await AddTwoFilesOfTheSameNameAsync(viewModel);
        string zipPath = _directory.PathOf("cursors.zip");
        window.Get<FakeStorageService>().PickedSavePath = zipPath;

        await viewModel.SaveAsZipCommand.ExecuteAsync(null);

        using ZipArchive archive = ZipFile.OpenRead(zipPath);
        Assert.Equal(["left-half.cur", "left-half (2).cur"], archive.Entries.Select(entry => entry.FullName));
        Assert.All(archive.Entries, entry => Assert.Equal(6, CurFile.Parse(ReadAllBytes(entry)).Images.Count));
    });

    [Fact]
    public Task SaveSelected_WritesOnlyThatCursorAndNamesTheChosenFile() => RunAsync(async (window, viewModel) =>
    {
        await viewModel.AddAsync([Copy(StaticSvg), Copy(AnimatedSvg)]);
        viewModel.Files[0].Hotspot = new SvgPoint(3, 2);
        FakeStorageService storage = window.Get<FakeStorageService>();
        storage.PickedSavePath = _directory.PathOf("renamed.cur");

        await viewModel.SaveSelectedCommand.ExecuteAsync(null);

        Assert.Equal("left-half.cur", storage.SuggestedName);
        Assert.Equal(6, CurFile.Parse(File.ReadAllBytes(storage.PickedSavePath)).Images.Count);
        Assert.Equal("renamed.cur saved", Assert.Single(window.Get<INotificationService>().Notifications).Title);
    });

    [Fact]
    public Task SaveSelected_PickerCanceled_DoesNothing() => RunAsync(async (window, viewModel) =>
    {
        await viewModel.AddAsync([Copy(StaticSvg)]);
        SetHotspots(viewModel, new SvgPoint(3, 2));

        await viewModel.SaveSelectedCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsSaving);
        Assert.Empty(window.Get<INotificationService>().Notifications);
    });

    [Fact]
    public Task CancelSaving_StopsAndSaysSo() => RunAsync(async (window, viewModel) =>
    {
        await viewModel.AddAsync([Copy("smil-hold.svg")]);
        SetHotspots(viewModel, new SvgPoint(3, 2));
        viewModel.PropertyChanged += (_, _) => { if (viewModel.IsSaving) viewModel.CancelSavingCommand.Execute(null); };

        await viewModel.SaveNextToSvgFilesCommand.ExecuteAsync(null);

        Assert.Equal("Saving canceled", Assert.Single(window.Get<INotificationService>().Notifications).Title);
        Assert.Empty(Directory.GetFiles(_directory.FullPath, "*.ani"));
        Assert.False(viewModel.IsSaving);
    });

    [Fact]
    public Task Previews_ShowThePixelTheHotspotFallsOnInEverySize() => RunAsync(async (window, viewModel) =>
    {
        await viewModel.AddAsync([Copy(StaticSvg)]);
        viewModel.SelectedFile!.Hotspot = new SvgPoint(3, 2);
        Assert.Equal(["Hotspot 3, 2", "Hotspot 4, 3", "Hotspot 6, 4", "Hotspot 9, 6", "Hotspot 12, 8", "Hotspot 24, 16"], viewModel.Previews.Select(preview => preview.HotspotText));

        CursorSizes.TryCreate([16, 40], out CursorSizes? sizes);
        window.Get<ISettingsService>().Update(settings => settings with { Output = settings.Output with { Sizes = sizes! } });

        Assert.Equal([(16, "Hotspot 1, 1"), (40, "Hotspot 3, 2")], viewModel.Previews.Select(preview => (preview.Size, preview.HotspotText)));
    });

    [Fact]
    public Task ChangeSizes_OpensTheOutputPage() => RunAsync((window, viewModel) =>
    {
        viewModel.ChangeSizesCommand.Execute(null);

        Assert.Equal(AppPage.Output, window.Get<INavigationService>().CurrentPage);
        return Task.CompletedTask;
    });

    private Task RunAsync(Func<TestWindow, ConvertViewModel, Task> test) => app.RunAsync(window => test(window, window.Get<ConvertViewModel>()));

    private string Copy(string testFile, params string[] folder)
    {
        string path = Path.Combine(Directory.CreateDirectory(_directory.PathOf(folder)).FullName, testFile);
        File.Copy(TestFiles.PathOf(testFile), path);
        return path;
    }

    private async Task AddTwoFilesOfTheSameNameAsync(ConvertViewModel viewModel)
    {
        await viewModel.AddAsync([Copy(StaticSvg, "first"), Copy(StaticSvg, "second")]);
        SetHotspots(viewModel, new SvgPoint(3, 2));
    }

    private static void SetHotspots(ConvertViewModel viewModel, SvgPoint hotspot)
    {
        foreach (CursorFileViewModel file in viewModel.Files.Where(file => file.IsUsable))
            file.Hotspot = hotspot;
    }

    private static byte[] ReadAllBytes(ZipArchiveEntry entry)
    {
        using Stream stream = entry.Open();
        using MemoryStream content = new();
        stream.CopyTo(content);
        return content.ToArray();
    }
}
