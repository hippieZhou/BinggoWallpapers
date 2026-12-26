using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.Models;

namespace BinggoWallpapers.Services.Impl;

public class DownloadSelectorService(
    ILocalSettingsService localSettingsService,
    IDownloadService downloadService) :
    SelectorService(localSettingsService), IDownloadSelectorService
{
    public string DownloadPath { get; private set; } = AppInfo.DefaultPicturesPath;

    protected override string SettingsKey => "AppDownload";

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        DownloadPath = await ReadFromSettingsAsync(AppInfo.DefaultPicturesPath);
    }

    public async Task SetRequestedDownloadPathAsync()
    {
        await downloadService.SetRequestedDownloadPathAsync(DownloadPath);
    }

    public async Task SetDownloadPathAsync(string picturesPath)
    {
        DownloadPath = picturesPath;

        await SetRequestedDownloadPathAsync();
        await SaveInSettingsAsync(DownloadPath);
    }
}
