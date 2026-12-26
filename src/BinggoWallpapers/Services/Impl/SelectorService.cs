using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Services.Contracts;

namespace BinggoWallpapers.Services.Impl;

public abstract class SelectorService(ILocalSettingsService localSettingsService)
{
    protected abstract string SettingsKey { get; }

    protected async Task<T> ReadFromSettingsAsync<T>(T defaultSetting)
    {
        var rawSetting = await localSettingsService.ReadSettingAsync<string>(SettingsKey);
        return !string.IsNullOrWhiteSpace(rawSetting)
            ? rawSetting is T t ? t : Json.ToObject<T>(rawSetting)
            : defaultSetting;
    }

    protected Task SaveInSettingsAsync<T>(T setting)
    {
        var rawSetting = setting is string str
            ? str
            : Json.Stringify(setting);

        return localSettingsService.SaveSettingAsync(SettingsKey, rawSetting);
    }
}
