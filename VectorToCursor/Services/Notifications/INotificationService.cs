using System.Collections.ObjectModel;

namespace VectorToCursor.Services.Notifications;

internal interface INotificationService
{
    ReadOnlyObservableCollection<AppNotification> Notifications { get; }

    void ShowInfo(string title, string message, NotificationAction? action = null);

    void ShowSuccess(string title, string message, NotificationAction? action = null);

    void ShowWarning(string title, string message, NotificationAction? action = null);

    void ShowError(string title, string message, NotificationAction? action = null);

    void ShowError(string message);

    /// <summary>Shows a notification that stays until it is closed or its action is used.</summary>
    void ShowPersistentSuccess(string title, string message, NotificationAction action);

    void Clear();
}
