namespace VectorToCursor.Services.Notifications;

internal sealed class ActionableException(string title, string message, NotificationAction? action = null) : Exception(message)
{
    public string Title { get; } = title;

    public NotificationAction? Action { get; } = action;
}
