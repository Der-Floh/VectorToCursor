using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using VectorToCursor.Domain;
using VectorToCursor.Services.Navigation;
using VectorToCursor.ViewModels;
using VectorToCursor.Views.Controls;

namespace VectorToCursor.Tests.App;

/// <summary>Uses the app like a person does: with a pointer, a keyboard and dropped files.</summary>
public sealed class MainViewTests(HeadlessApp app)
{
    private static readonly Rgba SquareColor = new(0x49, 0x87, 0xEE, 0xFF);

    [Fact]
    public Task Pages_AreAllDrawn() => app.RunAsync(window =>
    {
        List<RenderedWindow> pages = [];
        foreach (AppPage page in Enum.GetValues<AppPage>())
        {
            window.Get<INavigationService>().Navigate(page);
            pages.Add(window.Render());
        }

        Assert.All(pages, page => Assert.NotEqual(1, page.Pixels.Chunk(4).Select(pixel => BitConverter.ToInt32(pixel)).Distinct().Count()));
        Assert.Equal(pages.Count, pages.Select(page => Convert.ToHexString(page.Pixels)).Distinct().Count());
        return Task.CompletedTask;
    });

    [Fact]
    public Task DroppedSvg_IsDrawnInItsColors() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");

        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        Assert.Equal(SquareColor, window.Render()[window.PointIn(canvas, 0.45, 0.45)]);
    });

    [Fact]
    public Task ClickOnTheArtwork_SetsTheHotspotOnTheNearbyCorner() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        SvgPoint corner = file.Anchors[0];
        (double x, double y) = file.ToCanvas(corner);
        Point nearCorner = window.PointIn(window.Find<HotspotCanvas>(), x, y) + new Point(3, -2);

        window.Window.MouseDown(nearCorner, MouseButton.Left);
        window.Window.MouseUp(nearCorner, MouseButton.Left);

        Assert.Equal(corner, file.Hotspot);
    });

    [Fact]
    public Task ClickOnPartlyVisibleArtwork_DoesNotScrollItAwayUnderThePointer() => app.RunAsync(async window =>
    {
        window.Window.Width = 400;
        window.Window.Height = 600;
        await DropAsync(window, "blue-square.svg");
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        Point click = window.PointIn(canvas, 0.3, 0.1);

        window.Window.MouseDown(click, MouseButton.Left);

        Assert.True(canvas.IsFocused);
        Assert.Equal(click, window.PointIn(window.Find<HotspotCanvas>(), 0.3, 0.1));
    });

    [Fact]
    public Task Drag_MovesTheHotspotUntilTheButtonIsReleased() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        HotspotCanvas canvas = window.Find<HotspotCanvas>();

        window.Window.MouseDown(window.PointIn(canvas, 0.4, 0.4), MouseButton.Left);
        window.Window.MouseMove(window.PointIn(canvas, 1.5, 0.05), RawInputModifiers.LeftMouseButton);
        SvgPoint? dragged = file.Hotspot;
        window.Window.MouseUp(window.PointIn(canvas, 1.5, 0.05), MouseButton.Left);
        window.Window.MouseMove(window.PointIn(canvas, 0.6, 0.6));

        Assert.Equal(file.Artwork!.Bounds.SquareMinX + file.Artwork.Bounds.SquareSide, dragged?.X);
        Assert.Equal(dragged, file.Hotspot);
    });

    [Fact]
    public Task ArrowKeys_MoveTheHotspot() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        file.Hotspot = new SvgPoint(10, 10);
        window.Find<HotspotCanvas>().Focus();

        window.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        window.Window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Shift);

        Assert.Equal("Hotspot 11, 9.9", file.Status);
    });

    [Theory]
    [InlineData(1280, false)]
    [InlineData(400, true)]
    public Task WindowWidth_DecidesBetweenPaneAndTabs(double width, bool showsTabs) => app.RunAsync(window =>
    {
        window.Window.Width = width;
        window.Render();

        Assert.Equal(showsTabs, window.Find("BottomTabs").IsVisible);
        return Task.CompletedTask;
    });

    [Fact]
    public Task LastOfManyFiles_IsShownNextToTheEditor() => app.RunAsync(async window =>
    {
        using TemporaryDirectory directory = new();
        string[] paths = [.. Enumerable.Range(1, 17).Select(number => directory.PathOf($"cursor{number}.svg"))];
        foreach (string path in paths)
            File.Copy(TestFiles.PathOf("blue-square.svg"), path);
        ConvertViewModel viewModel = window.Get<ConvertViewModel>();
        await viewModel.AddAsync(paths);

        viewModel.SelectedFile = viewModel.Files[^1];
        window.Render();

        ListBoxItem card = window.FindAll<ListBoxItem>().Single(item => item.DataContext == viewModel.SelectedFile);
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        double bottom = window.Window.Height;
        Assert.All([card, canvas], (Control control) =>
        {
            Assert.InRange(window.PointIn(control, 0, 0).Y, 0, bottom);
            Assert.InRange(window.PointIn(control, 1, 1).Y, 0, bottom);
        });
    });

    private static async Task DropAsync(TestWindow window, string testFile)
    {
        IStorageFile file = await window.Window.StorageProvider.TryGetFileFromPathAsync(TestFiles.PathOf(testFile)) ?? throw new FileNotFoundException(testFile);
        DataTransfer data = new();
        data.Add(DataTransferItem.CreateFile(file));
        Point position = new(200, 200);

        window.Window.DragDrop(position, RawDragEventType.DragEnter, data, DragDropEffects.Copy);
        window.Window.DragDrop(position, RawDragEventType.Drop, data, DragDropEffects.Copy);
        await window.WaitUntilAsync(() => window.Get<ConvertViewModel>().SelectedFile is not null);
    }
}
