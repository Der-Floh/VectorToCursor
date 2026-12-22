using CommunityToolkit.Mvvm.Input;
using FluentAvalonia.UI.Controls;

namespace VectorToCursor.Services.Notifications;

internal sealed class AppNotification
{
    public required string Title { get; init; }

    public required string Message { get; init; }

    public required FAInfoBarSeverity Severity { get; init; }

    public required IRelayCommand CloseCommand { get; init; }

    public string? ActionLabel { get; init; }

    public IRelayCommand? ActionCommand { get; init; }

    public bool HasAction => ActionCommand is not null;

    public override string ToString() => $"{Severity}: {Title}";
}
