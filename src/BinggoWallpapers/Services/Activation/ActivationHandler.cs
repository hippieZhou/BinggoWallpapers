// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Services.Activation;

// Extend this class to implement new ActivationHandlers. See DefaultActivationHandler for an example.
// https://github.com/microsoft/TemplateStudio/blob/main/docs/WinUI/activation.md
public abstract class ActivationHandler<T>
    where T : class
{
    protected virtual bool CanHandleInternal(T args) => true;

    protected abstract Task HandleInternalAsync(T args);

    public bool CanHandle(object args) => args is T typedArgs && CanHandleInternal(typedArgs);

    public Task HandleAsync(object args) => HandleInternalAsync((T)args);
}
