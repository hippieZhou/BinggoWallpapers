// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.Activation;
using BinggoWallpapers.WinUI.Selectors;
using Microsoft.UI.Xaml;

namespace BinggoWallpapers.WinUI.Services.Impl;

public class ActivationService(
    ActivationHandler<LaunchActivatedEventArgs> defaultHandler,
    IEnumerable<IActivationHandler> activationHandlers,
    IDownloadSelectorService downloadSelectorService,
    ILanguageSelectorService languageSelectorService,
    IMarketSelectorService regionSelectorService,
    IThemeSelectorService themeSelectorService,
    ILoggingSelectorService loggingSelectorService,
    IStartupSelectorService startupSelectorService) : IActivationService
{
    private bool _isInitialized;

    public async Task ActivateAsync(object activationArgs)
    {
        if (!_isInitialized)
        {
            await InitializeAsync();
        }

        await HandleActivationAsync(activationArgs);

        App.MainWindow.Activate();

        if (!_isInitialized)
        {
            await StartupAsync();
            _isInitialized = true;
        }
    }

    private async Task HandleActivationAsync(object activationArgs)
    {
        var activationHandler = activationHandlers.FirstOrDefault(h => h.CanHandle(activationArgs));
        if (activationHandler != null)
        {
            await activationHandler.HandleAsync(activationArgs);
        }

        if (defaultHandler.CanHandle(activationArgs))
        {
            await defaultHandler.HandleAsync(activationArgs);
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
