namespace BinggoWallpapers.Services.Contracts;

public interface IDownloadSelectorService
{
    string DownloadPath { get; }

    Task InitializeAsync(CancellationToken none = default);
    Task SetRequestedDownloadPathAsync();

    Task SetDownloadPathAsync(string picturesPath);
}
