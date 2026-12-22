namespace VectorToCursor.Services.Lifetime;

internal interface IAppLifetimeService
{
    event EventHandler? Exiting;

    void Shutdown();
}
