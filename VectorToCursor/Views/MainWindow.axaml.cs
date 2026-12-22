using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using FluentAvalonia.UI.Windowing;
using VectorToCursor.Services.Settings;
using VectorToCursor.Views.Interop;

namespace VectorToCursor.Views;

internal sealed partial class MainWindow : FAAppWindow
{
    private const double TitleBarHeight = 48;
    private static readonly Uri IconUri = new("avares://VectorToCursor/Assets/icon.ico");

    private readonly ISettingsService _settingsService;
    private Size _restoredSize;
    private bool _isMaximized;

    public MainWindow(MainView mainView, ISettingsService settingsService)
    {
        InitializeComponent();

        _settingsService = settingsService;
        ((Window)this).Icon = new WindowIcon(AssetLoader.Open(IconUri));
        TitleBar.ExtendsContentIntoTitleBar = true;
        ApplyTitleBarHeight(settingsService.Current.UiScale);
        RestoreSize(settingsService.Current.WindowSize ?? new WindowSize(Width, Height, IsMaximized: false));
        Content = mainView;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _settingsService.Changed += OnSettingsChanged;
        Resized += OnResized;
        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Attach(this);
        if (IsWindows11)
            UseMicaBackdrop();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel)
            return;

        SaveSize();
        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Detach(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        Resized -= OnResized;
        _settingsService.Changed -= OnSettingsChanged;
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && change.GetNewValue<WindowState>() is WindowState state and not WindowState.Minimized)
            _isMaximized = state == WindowState.Maximized;
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) => ApplyTitleBarHeight(settings.UiScale);

    private void OnResized(object? sender, WindowResizedEventArgs e)
    {
        if (e.Reason == WindowResizeReason.User && WindowState == WindowState.Normal)
            _restoredSize = e.ClientSize;
    }

    private void ApplyTitleBarHeight(double uiScale)
    {
        TitleBar.Height = TitleBarHeight * uiScale;
        ExtendClientAreaTitleBarHeightHint = TitleBarHeight * uiScale;
    }

    private void RestoreSize(WindowSize windowSize)
    {
        _restoredSize = FitToWorkingArea(new Size(windowSize.Width, windowSize.Height));
        Width = _restoredSize.Width;
        Height = _restoredSize.Height;
        if (windowSize.IsMaximized)
            WindowState = WindowState.Maximized;
    }

    private Size FitToWorkingArea(Size size)
    {
        if ((Screens.ScreenFromWindow(this) ?? Screens.Primary) is not Screen screen)
            return size;

        Size workingArea = screen.WorkingArea.ToRect(screen.Scaling).Size;
        return new Size(Math.Min(size.Width, workingArea.Width), Math.Min(size.Height, workingArea.Height));
    }

    private void SaveSize()
    {
        WindowSize windowSize = new(Math.Round(_restoredSize.Width), Math.Round(_restoredSize.Height), _isMaximized);
        _settingsService.Update(settings => settings with { WindowSize = windowSize });
    }

    private void UseMicaBackdrop()
    {
        TitleBar.BackgroundColor = Colors.Transparent;
        TitleBar.InactiveBackgroundColor = Colors.Transparent;
        TitleBar.ButtonBackgroundColor = Colors.Transparent;
        TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Mica];
    }
}
