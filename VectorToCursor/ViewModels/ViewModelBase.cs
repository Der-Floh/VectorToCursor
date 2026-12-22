using CommunityToolkit.Mvvm.ComponentModel;
using VectorToCursor.Services.Notifications;

namespace VectorToCursor.ViewModels;

internal abstract class ViewModelBase(INotificationService notificationService) : ObservableObject
{
    /// <summary>Runs an action the user started and shows a notification when it fails.</summary>
    protected async Task RunGuardedAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            await action();
        }
        catch (ActionableException exception)
        {
            notificationService.ShowError(exception.Title, exception.Message, exception.Action);
        }
        catch (Exception exception)
        {
            notificationService.ShowError(exception.Message);
        }
    }

    /// <summary>
    /// Like <see cref="RunGuardedAsync"/>, for actions that open a file or folder picker. Browsers other than Chromium never
    /// report that a picker was canceled, so there the command must not wait for it, or it would stay disabled.
    /// </summary>
    protected Task RunGuardedWithPickerAsync(Func<Task> action)
    {
        Task task = RunGuardedAsync(action);
        return OperatingSystem.IsBrowser() ? Task.CompletedTask : task;
    }
}
