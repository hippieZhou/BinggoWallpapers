// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Helpers;
using BinggoWallpapers.Core.Services;
using BinggoWallpapers.WinUI.Extensions;
using BinggoWallpapers.WinUI.Helpers;
using BinggoWallpapers.WinUI.Models;
using BinggoWallpapers.WinUI.Options;
using Microsoft.Extensions.Options;

namespace BinggoWallpapers.WinUI.Services.Impl;

public sealed class LocalSettingsService : ILocalSettingsService, IDisposable
{
    private const string DefaultApplicationDataFolder = "BinggoWallpapers.WinUI/ApplicationData";
    private const string DefaultLocalSettingsFile = "LocalSettings.json";

    private readonly ILocalStorageService _localStorageService;
    private readonly string _applicationDataFolder;
    private readonly string _localSettingsFile;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    private Dictionary<string, string> _settings = [];
    private bool _isInitialized;

    public LocalSettingsService(ILocalStorageService localStorageService, IOptions<LocalSettingsOptions> options)
    {
        _localStorageService = localStorageService;
        var opts = options.Value;

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _applicationDataFolder = Path.Combine(localAppData, opts.ApplicationDataFolder ?? DefaultApplicationDataFolder);
        _localSettingsFile = opts.LocalSettingsFile ?? DefaultLocalSettingsFile;
    }

    public async Task<T?> ReadSettingAsync<T>(string key)
    {
        if (RuntimeHelper.IsMSIX)
        {
            return await AppInfo.LocalSettings.ReadAsync<T>(key);
        }

        await _syncLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await EnsureInitializedCoreAsync().ConfigureAwait(false);
            if (_settings.TryGetValue(key, out var json) && !string.IsNullOrEmpty(json))
            {
                return Json.ToObject<T>(json);
            }

            return default;
        }
        finally
        {
            _syncLock.Release();
        }
    }

    public async Task SaveSettingAsync<T>(string key, T value)
    {
        if (RuntimeHelper.IsMSIX)
        {
            await AppInfo.LocalSettings.SaveAsync(key, value);
            return;
        }

        await _syncLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await EnsureInitializedCoreAsync().ConfigureAwait(false);
            _settings[key] = Json.Stringify(value);
            await _localStorageService.SaveAsync(_applicationDataFolder, _localSettingsFile, _settings).ConfigureAwait(false);
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task EnsureInitializedCoreAsync()
    {
        if (_isInitialized)
        {
            return;
        }

        _settings = await _localStorageService
            .ReadAsync<Dictionary<string, string>>(_applicationDataFolder, _localSettingsFile)
            .ConfigureAwait(false) ?? [];
        _isInitialized = true;
    }

    public void Dispose() => _syncLock.Dispose();
}
