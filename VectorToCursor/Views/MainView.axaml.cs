using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using FluentAvalonia.UI.Controls;
using VectorToCursor.Services.Navigation;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;
using VectorToCursor.Services.TopLevels;

namespace VectorToCursor.Views;

internal sealed partial class MainView : UserControl
{
    private const double CompactWidth = 640;
    private const double NarrowWidth = 1020;
    private const string CompactClass = "compact";
    private const string NarrowClass = "narrow";
    private const string WebClass = "web";
    private const string PreviewClass = "preview";

    private readonly Dictionary<AppPage, Control> _pages;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private readonly ITopLevelProvider _topLevelProvider;
    private bool _isShowingPage;
    private double _uiScale = 1;

    public MainView(ConvertPage convertPage, OutputPage outputPage, SettingsPage settingsPage, INotificationService notificationService, INavigationService navigationService, ISettingsService settingsService, ITopLevelProvider topLevelProvider)
    {
        InitializeComponent();

        _pages = new Dictionary<AppPage, Control>
        {
            [AppPage.Convert] = convertPage,
            [AppPage.Preview] = convertPage,
            [AppPage.Output] = outputPage,
            [AppPage.Settings] = settingsPage,
        };
        _navigationService = navigationService;
        _settingsService = settingsService;
        _topLevelProvider = topLevelProvider;

        PageHost.Children.AddRange(_pages.Values.Distinct());
        Classes.Set(WebClass, OperatingSystem.IsBrowser());
        NotificationHost.ItemsSource = notificationService.Notifications;
        GetWindowsAppLink.NavigateUri = new Uri(AppInfo.LatestReleaseUrl);
        ShowPage(navigationService.CurrentPage);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _navigationService.Navigated += OnNavigated;
        _settingsService.Changed += OnSettingsChanged;
        if (TopLevel.GetTopLevel(this) is TopLevel topLevel)
        {
            _topLevelProvider.SetTopLevel(topLevel);
            TitleBarHost.IsVisible = topLevel is not Window || OperatingSystem.IsWindows();
        }
        ApplyUiScale(_settingsService.Current.UiScale);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _navigationService.Navigated -= OnNavigated;
        _settingsService.Changed -= OnSettingsChanged;
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateLayoutMode(e.NewSize.Width);
    }

    private void UpdateLayoutMode(double width)
    {
        if (width <= 0)
            return;

        bool isCompact = width / _uiScale < CompactWidth;
        Classes.Set(CompactClass, isCompact);
        Classes.Set(NarrowClass, width / _uiScale < NarrowWidth);
        NavView.IsPaneVisible = !isCompact;
        BottomTabs.IsVisible = isCompact;
        GetWindowsAppLink.IsVisible = OperatingSystem.IsBrowser() && !isCompact;
    }

    private void ApplyUiScale(double scale)
    {
        _uiScale = scale;
        ScaleHost.LayoutTransform = new ScaleTransform(scale, scale);
        UpdateLayoutMode(Bounds.Width);
    }

    private void OnSettingsChanged(object? sender, AppSettings settings)
    {
        if (settings.UiScale != _uiScale)
            ApplyUiScale(settings.UiScale);
    }

    private void OnNavigated(object? sender, AppPage page) => ShowPage(page);

    private void ShowPage(AppPage page)
    {
        Classes.Set(PreviewClass, page == AppPage.Preview);
        foreach (Control view in PageHost.Children)
            view.IsVisible = view == _pages[page];

        _isShowingPage = true;
        NavView.SelectedItem = NavView.MenuItems.Concat(NavView.FooterMenuItems).OfType<FANavigationViewItem>().First(item => Shows(item, page));
        foreach (RadioButton tab in TabStrip.Children.OfType<RadioButton>())
            tab.IsChecked = Shows(tab, page);
        _isShowingPage = false;
    }

    private static bool Shows(Control control, AppPage page) => control.Tag is AppPage target && target == page;

    private void NavView_SelectionChanged(object? sender, FANavigationViewSelectionChangedEventArgs e)
    {
        if (!_isShowingPage && e.SelectedItem is FANavigationViewItem { Tag: AppPage page })
            _navigationService.Navigate(page);
    }

    private void Tab_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (!_isShowingPage && sender is RadioButton { IsChecked: true, Tag: AppPage page })
            _navigationService.Navigate(page);
    }
}
