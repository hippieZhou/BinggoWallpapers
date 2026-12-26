using BinggoWallpapers.Services.Contracts;
using CommunityToolkit.WinUI;
using Microsoft.UI.Dispatching;

namespace BinggoWallpapers.Services.Impl;

public sealed class UIDispatcher(DispatcherQueue dispatcherQueue) : IUIDispatcher
{
    public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        return dispatcherQueue.EnqueueAsync(action, priority);
    }

    public Task EnqueueAsync(Func<Task> func, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        return dispatcherQueue.EnqueueAsync(func, priority);
    }
}

