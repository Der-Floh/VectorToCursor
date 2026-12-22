namespace VectorToCursor.Services.Navigation;

internal interface INavigationService
{
    AppPage CurrentPage { get; }

    event EventHandler<AppPage>? Navigated;

    void Navigate(AppPage page);
}
