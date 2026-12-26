using Microsoft.UI.Dispatching;

namespace BinggoWallpapers.Services.Contracts;

public interface IUIDispatcher
{
    Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal);

    Task EnqueueAsync(Func<Task> func, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal);
}
