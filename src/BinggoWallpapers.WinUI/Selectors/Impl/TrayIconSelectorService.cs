// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.Services;

namespace BinggoWallpapers.WinUI.Selectors.Impl;

public class TrayIconSelectorService(
    ILocalSettingsService localSettingsService) :
    SelectorService(localSettingsService), ITrayIconSelectorService
{
    protected override string SettingsKey => "TrayIconEnabled";

    public bool IsEnabled { get; private set; } = false;

    public async Task InitializeAsync()
    {
        IsEnabled = await ReadFromSettingsAsync(false);
    }

    public async Task ToggleAsync(bool value)
    {
        IsEnabled = value;

        await SetRequestedTrayIconAsync();
        await SaveInSettingsAsync(IsEnabled);
    }

    public Task SetRequestedTrayIconAsync()
    {
        return Task.CompletedTask;
    }
}
