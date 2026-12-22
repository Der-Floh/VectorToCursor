using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using VectorToCursor.Domain;
using VectorToCursor.Views;

namespace VectorToCursor.Tests.App;

/// <summary>A window that shows the app, and access to the services behind it.</summary>
internal sealed class TestWindow : IDisposable
{
    private readonly IServiceProvider _services = ((VectorToCursor.App?)Application.Current)?.Services ?? throw new InvalidOperationException("The app is not running.");

    public TestWindow()
    {
        Window = new Window { Width = 1280, Height = 880, Content = _services.GetRequiredService<MainView>() };
        Window.Show();
    }

    public Window Window { get; }

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    /// <summary>The only control of its type that is on the screen.</summary>
    public T Find<T>() where T : Control => FindAll<T>().Single();

    public IReadOnlyList<T> FindAll<T>() where T : Control
    {
        Dispatcher.UIThread.RunJobs();
        return [.. Window.GetVisualDescendants().OfType<T>().Where(control => control.IsEffectivelyVisible)];
    }

    public Control Find(string name) => Window.GetVisualDescendants().OfType<Control>().Single(control => control.Name == name);

    /// <summary>The point of the window at a position within a control, given as fractions of its size.</summary>
    public Point PointIn(Control control, double x, double y) =>
        control.TranslatePoint(new Point(control.Bounds.Width * x, control.Bounds.Height * y), Window) ?? throw new InvalidOperationException("The control is not in the window.");

    public async Task WaitUntilAsync(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (!condition())
            await Task.Delay(TimeSpan.FromMilliseconds(5), timeout.Token);
    }

    public RenderedWindow Render()
    {
        using WriteableBitmap frame = Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("Nothing was rendered.");
        using ILockedFramebuffer buffer = frame.Lock();
        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);
        return new RenderedWindow(pixels, buffer.RowBytes);
    }

    public void Dispose() => Window.Close();
}

/// <summary>The pixels of a window in RGBA order.</summary>
internal sealed record RenderedWindow(byte[] Pixels, int RowBytes)
{
    public Rgba this[Point point]
    {
        get
        {
            int offset = (int)point.Y * RowBytes + (int)point.X * 4;
            return new Rgba(Pixels[offset], Pixels[offset + 1], Pixels[offset + 2], Pixels[offset + 3]);
        }
    }
}
