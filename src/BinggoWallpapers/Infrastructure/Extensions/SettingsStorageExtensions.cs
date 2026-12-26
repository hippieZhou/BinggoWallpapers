// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Infrastructure.Helpers;
using Windows.Storage;

namespace BinggoWallpapers.Infrastructure.Extensions;

public static class SettingsStorageExtensions
{
    public static Task SaveAsync<T>(this ApplicationDataContainer settings, string key, T value)
    {
        settings.SaveString(key, Json.Stringify(value));
        return Task.CompletedTask;
    }

    public static void SaveString(this ApplicationDataContainer settings, string key, string value)
    {
        settings.Values[key] = value;
    }

    public static Task<T?> ReadAsync<T>(this ApplicationDataContainer settings, string key)
    {
        if (settings.Values.TryGetValue(key, out var obj) && obj is string str)
        {
            return Task.FromResult(Json.ToObject<T>(str));
        }

        return Task.FromResult<T?>(default);
    }
}
