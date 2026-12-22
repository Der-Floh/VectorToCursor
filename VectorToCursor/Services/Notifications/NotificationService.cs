using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using FluentAvalonia.UI.Controls;
using Microsoft.Extensions.Logging;

namespace VectorToCursor.Services.Notifications;

internal sealed class NotificationService : INotificationService
{
    private const int MaximumVisibleNotifications = 3;
    private const string ErrorTitle = "Something went wrong";
    private static readonly TimeSpan AutoCloseDelay = TimeSpan.FromSeconds(8);

    private readonly ObservableCollection<AppNotification> _notifications = [];
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
        Notifications = new ReadOnlyObservableCollection<AppNotification>(_notifications);
    }

    public ReadOnlyObservableCollection<AppNotification> Notifications { get; }

    public void ShowInfo(string title, string message, NotificationAction? action = null) =>
        Show(title, message, FAInfoBarSeverity.Informational, action, closesItself: true);

    public void ShowSuccess(string title, string message, NotificationAction? action = null) =>
        Show(title, message, FAInfoBarSeverity.Success, action, closesItself: true);

    public void ShowWarning(string title, string message, NotificationAction? action = null) =>
        Show(title, message, FAInfoBarSeverity.Warning, action, closesItself: false);

    public void ShowError(string title, string message, NotificationAction? action = null) =>
        Show(title, message, FAInfoBarSeverity.Error, action, closesItself: false);

    public void ShowError(string message) => ShowError(ErrorTitle, message);

    public void ShowPersistentSuccess(string title, string message, NotificationAction action) =>
        Show(title, message, FAInfoBarSeverity.Success, action, closesItself: false);

    public void Clear() => _notifications.Clear();

    private void Show(string title, string message, FAInfoBarSeverity severity, NotificationAction? action, bool closesItself)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Show(title, message, severity, action, closesItself));
            return;
        }

        AppNotification notification = Create(title, message, severity, action);
        _logger.LogDebug("Showing notification: severity={Severity}, title={Title}", severity, title);

        _notifications.Add(notification);
        while (_notifications.Count > MaximumVisibleNotifications)
            _notifications.RemoveAt(0);

        if (closesItself)
            DispatcherTimer.RunOnce(() => _notifications.Remove(notification), AutoCloseDelay);
    }

    private AppNotification Create(string title, string message, FAInfoBarSeverity severity, NotificationAction? action)
    {
        AppNotification? notification = null;
        notification = new AppNotification
        {
            Title = title,
            Message = message,
            Severity = severity,
            CloseCommand = new RelayCommand(() => _notifications.Remove(notification!)),
            ActionLabel = action?.Label,
            ActionCommand = action is null ? null : new RelayCommand(() =>
            {
                _notifications.Remove(notification!);
                action.Execute();
            }),
        };
        return notification;
    }
}
