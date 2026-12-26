// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.ViewModels;
using Microsoft.UI.Xaml;

namespace BinggoWallpapers.Services.Activation;

public class DefaultActivationHandler(INavigationService navigationService) : ActivationHandler<LaunchActivatedEventArgs>
{
    protected override bool CanHandleInternal(LaunchActivatedEventArgs args)
    {
        // None of the ActivationHandlers has handled the activation.
        return navigationService.Frame?.Content == null;
    }

    protected override Task HandleInternalAsync(LaunchActivatedEventArgs args)
    {
        navigationService.NavigateTo<HomeViewModel>(args.Arguments);
        return Task.CompletedTask;
    }
}
