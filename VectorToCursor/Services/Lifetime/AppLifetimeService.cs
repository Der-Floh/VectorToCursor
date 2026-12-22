using Avalonia.Controls.ApplicationLifetimes;

namespace VectorToCursor.Services.Lifetime;

internal sealed class AppLifetimeService : IAppLifetimeService
{
    private readonly IControlledApplicationLifetime? _lifetime;

    public AppLifetimeService(IApplicationLifetime? lifetime)
    {
        _lifetime = lifetime as IControlledApplicationLifetime;
        _lifetime?.Exit += (_, _) => Exiting?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Exiting;

    public void Shutdown() => _lifetime?.Shutdown();
}
