using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using VectorToCursor.Domain;
using VectorToCursor.Services.Navigation;
using VectorToCursor.ViewModels;
using VectorToCursor.Views;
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

        Assert.Equal(SquareColor, window.Render()[PointOnArtwork(window, 0.45, 0.45)]);
    });

    [Fact]
    public Task ClickOnTheArtwork_SetsTheHotspotOnTheNearbyCorner() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        SvgPoint corner = file.Anchors[0];
        (double x, double y) = file.ToCanvas(corner);
        Point nearCorner = PointOnArtwork(window, x, y) + new Point(3, -2);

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

        window.Window.MouseDown(PointOnArtwork(window, 0.4, 0.4), MouseButton.Left);
        window.Window.MouseMove(PointOnArtwork(window, 1.5, 0.05), RawInputModifiers.LeftMouseButton);
        SvgPoint? dragged = file.Hotspot;
        window.Window.MouseUp(PointOnArtwork(window, 1.5, 0.05), MouseButton.Left);
        window.Window.MouseMove(PointOnArtwork(window, 0.6, 0.6));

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

    [Fact]
    public Task LargerWindow_GivesTheArtworkMoreRoom() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        Size before = window.Find<HotspotCanvas>().Bounds.Size;

        window.Window.Width += 300;
        window.Window.Height += 200;

        Assert.Equal(before + new Size(300, 200), window.Find<HotspotCanvas>().Bounds.Size);
    });

    [Fact]
    public Task Wheel_ZoomsInOnWhatIsUnderThePointer() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        Point pointer = PointOnArtwork(window, 0.62, 0.31);

        window.Window.MouseWheel(pointer, new Vector(0, 6));
        window.Window.MouseDown(pointer, MouseButton.Left);

        Assert.Equal(8, window.Find<HotspotCanvas>().View.Zoom, 1e-9);
        Assert.Equal(0.62 * 32, file.Hotspot!.Value.X, 0.01);
        Assert.Equal(0.31 * 32, file.Hotspot.Value.Y, 0.01);
    });

    [Fact]
    public Task Wheel_WhereThePageScrolls_ZoomsOnlyWithCtrl() => app.RunAsync(async window =>
    {
        window.Window.Width = 400;
        window.Window.Height = 600;
        await DropAsync(window, "blue-square.svg");
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        Point pointer = PointOnArtwork(window, 0.5, 0.1);

        window.Window.MouseWheel(pointer, new Vector(0, -1));
        Assert.Equal(CanvasView.Whole, canvas.View);
        Assert.True(PointOnArtwork(window, 0.5, 0.1).Y < pointer.Y);

        window.Window.MouseWheel(pointer, new Vector(0, 1), RawInputModifiers.Control);
        Assert.False(canvas.View.IsWhole);
    });

    [Fact]
    public Task ZoomButtons_GoToTheNextDoublingAndBack() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        Assert.False(FindButton(window, "Zoom out").IsEffectivelyEnabled);
        window.Window.MouseWheel(PointOnArtwork(window, 0.5, 0.5), new Vector(0, 1));

        Click(window, "Zoom in");
        Assert.Equal(2, canvas.View.Zoom, 1e-9);
        Click(window, "Zoom in");
        Assert.Equal(4, canvas.View.Zoom, 1e-9);
        Click(window, "Zoom out");
        Assert.Equal(2, canvas.View.Zoom, 1e-9);
        Click(window, "Show everything");
        Assert.Equal(CanvasView.Whole, canvas.View);
    });

    [Fact]
    public Task RightDrag_MovesTheZoomedArtworkInsteadOfTheHotspot() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        Point pointer = PointOnArtwork(window, 0.5, 0.5);
        window.Window.MouseWheel(pointer, new Vector(0, 6));

        window.Window.MouseDown(pointer, MouseButton.Right);
        window.Window.MouseMove(pointer + new Point(70, -30), RawInputModifiers.RightMouseButton);
        window.Window.MouseUp(pointer + new Point(70, -30), MouseButton.Right);
        window.Window.MouseMove(pointer);

        Point moved = PointOnArtwork(window, 0.5, 0.5);
        Assert.Equal(pointer.X + 70, moved.X, 1e-6);
        Assert.Equal(pointer.Y - 30, moved.Y, 1e-6);
        Assert.Null(window.Get<ConvertViewModel>().SelectedFile!.Hotspot);
    });

    [Fact]
    public Task TwoFingers_ZoomWithoutChangingTheHotspot() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        file.Hotspot = new SvgPoint(9, 9);
        Point middle = PointOnArtwork(window, 0.6, 0.6);

        IHeadlessTouchPointer first = window.Window.TouchBegin(middle - new Point(20, 0));
        IHeadlessTouchPointer second = window.Window.TouchBegin(middle + new Point(20, 0));
        window.Window.TouchMove(first, middle - new Point(60, 0));
        window.Window.TouchMove(second, middle + new Point(60, 0));
        window.Window.TouchEnd(second, middle + new Point(60, 0));
        window.Window.TouchMove(first, middle);
        window.Window.TouchEnd(first, middle);

        Point after = PointOnArtwork(window, 0.6, 0.6);
        Assert.Equal(3, window.Find<HotspotCanvas>().View.Zoom, 1e-9);
        Assert.Equal(middle.X, after.X, 1e-6);
        Assert.Equal(middle.Y, after.Y, 1e-6);
        Assert.Equal(new SvgPoint(9, 9), file.Hotspot);
    });

    [Fact]
    public Task Keys_ZoomInOnTheHotspotAndKeepItInView() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        CursorFileViewModel file = window.Get<ConvertViewModel>().SelectedFile!;
        file.Hotspot = new SvgPoint(4, 28);
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        canvas.Focus();
        Point hotspot = PointOnArtwork(window, 4.0 / 32, 28.0 / 32);

        for (int press = 0; press < 4; press++)
            window.Window.KeyPressQwerty(PhysicalKey.NumPadAdd, RawInputModifiers.None);
        Point zoomed = PointOnArtwork(window, 4.0 / 32, 28.0 / 32);
        Assert.Equal(16, canvas.View.Zoom, 1e-9);
        Assert.Equal(hotspot.X, zoomed.X, 1e-6);

        for (int press = 0; press < 40; press++)
            window.Window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Assert.Equal(4 + 40.0 / 8, file.Hotspot!.Value.X, 1e-9);
        Assert.InRange(PointOnArtwork(window, file.Hotspot.Value.X / 32, 28.0 / 32).X, window.PointIn(canvas, 0, 0).X, window.PointIn(canvas, 1, 0).X);

        window.Window.KeyPressQwerty(PhysicalKey.Digit0, RawInputModifiers.None);
        Assert.Equal(CanvasView.Whole, canvas.View);
    });

    [Fact]
    public Task SelectingAnotherFile_ShowsItWhole() => app.RunAsync(async window =>
    {
        ConvertViewModel viewModel = window.Get<ConvertViewModel>();
        await viewModel.AddAsync([TestFiles.PathOf("blue-square.svg"), TestFiles.PathOf("left-half.svg")]);
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        window.Window.MouseWheel(PointOnArtwork(window, 0.5, 0.5), new Vector(0, 6));

        viewModel.SelectedFile = viewModel.Files[1];

        Assert.Equal(CanvasView.Whole, canvas.View);
    });

    [Fact]
    public Task PreviewPage_ShowsEverySizeInABoxOfItsOwn() => app.RunAsync(async window =>
    {
        await window.Get<ConvertViewModel>().AddAsync([TestFiles.PathOf("blue-square.svg")]);

        window.Get<INavigationService>().Navigate(AppPage.Preview);

        Assert.Empty(window.FindAll<HotspotCanvas>());
        IReadOnlyList<SizePreviewView> boxes = window.FindAll<SizePreviewView>();
        Assert.Equal([32, 48, 64, 96, 128, 256], boxes.Select(box => box.FindDescendantOfType<ArtworkView>()!.Bounds.Width));
        Rect[] areas = [.. boxes.Select(box => new Rect(window.PointIn(box, 0, 0), window.PointIn(box, 1, 1)))];
        Assert.All(areas, area => Assert.DoesNotContain(areas, other => other != area && other.Intersects(area)));
    });

    [Fact]
    public Task KeyboardFocus_IsOutlined() => app.RunAsync(async window =>
    {
        await DropAsync(window, "blue-square.svg");
        Control card = window.FindAll<ListBoxItem>().Single(item => item.DataContext is CursorFileViewModel);

        Assert.All([FindButton(window, "Zoom in"), window.Find<HotspotCanvas>(), card], (Control control) =>
        {
            Rgba[] before = EdgeOf(control);
            control.Focus(NavigationMethod.Tab);
            Assert.NotEqual(before, EdgeOf(control));
        });

        Rgba[] EdgeOf(Control control)
        {
            RenderedWindow rendered = window.Render();
            Point left = window.PointIn(control, 0, 0.5);
            return [.. Enumerable.Range(0, 6).Select(x => rendered[left + new Point(x, 0)])];
        }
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

    private static Button FindButton(TestWindow window, string name) => window.FindAll<Button>().Single(button => AutomationProperties.GetName(button) == name);

    private static void Click(TestWindow window, string buttonName)
    {
        Point center = window.PointIn(FindButton(window, buttonName), 0.5, 0.5);
        window.Window.MouseDown(center, MouseButton.Left);
        window.Window.MouseUp(center, MouseButton.Left);
    }

    /// <summary>The point of the window at a position on the artwork, given as fractions of the square around it.</summary>
    private static Point PointOnArtwork(TestWindow window, double x, double y)
    {
        HotspotCanvas canvas = window.Find<HotspotCanvas>();
        Rect artwork = canvas.View.CanvasIn(canvas.Bounds.Size);
        return window.PointIn(canvas, 0, 0) + artwork.TopLeft + new Point(x * artwork.Width, y * artwork.Height);
    }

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
