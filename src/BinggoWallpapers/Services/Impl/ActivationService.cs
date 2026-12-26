// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Services.Activation;
using BinggoWallpapers.Services.Contracts;
using Microsoft.UI.Xaml;

namespace BinggoWallpapers.Services.Impl;

public class ActivationService(
    ActivationHandler<LaunchActivatedEventArgs> defaultHandler,
    IDownloadSelectorService downloadSelectorService,
    ILanguageSelectorService languageSelectorService,
    IMarketSelectorService regionSelectorService,
    IThemeSelectorService themeSelectorService,
    ILoggingSelectorService loggingSelectorService,
    IStartupSelectorService startupSelectorService) : IActivationService
{
    private int _initialized;

    public async Task ActivateAsync(object activationArgs)
    {
        var isFirstActivation = Interlocked.CompareExchange(ref _initialized, 1, 0) == 0;
        if (isFirstActivation)
        {
            await InitializeAsync();
        }

        if (defaultHandler.CanHandle(activationArgs))
        {
            await defaultHandler.HandleAsync(activationArgs);
        }

        App.MainWindow.Activate();

        if (isFirstActivation)
        {
            await StartupAsync();
        }
    }

    private async Task InitializeAsync()
    {
        await downloadSelectorService.InitializeAsync().ConfigureAwait(false);
        await languageSelectorService.InitializeAsync().ConfigureAwait(false);
        await regionSelectorService.InitializeAsync().ConfigureAwait(false);
        await themeSelectorService.InitializeAsync().ConfigureAwait(false);
        await loggingSelectorService.InitializeAsync().ConfigureAwait(false);
        await startupSelectorService.InitializeAsync().ConfigureAwait(false);
    }

    private async Task StartupAsync()
    {
        await downloadSelectorService.SetRequestedDownloadPathAsync();
        await languageSelectorService.SetRequestedLanguageAsync();
        await themeSelectorService.SetRequestedThemeAsync();
        await startupSelectorService.SetRequestedStartupAsync();
    }
}
