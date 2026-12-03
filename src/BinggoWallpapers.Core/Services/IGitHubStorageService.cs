// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Core.Services;

/// <summary>
/// 远端归档同步进度信息
/// </summary>
public sealed record ArchiveSyncProgress(
    int CompletedFiles,
    int TotalFiles,
    int SavedCount,
    string CurrentMarket,
    string Message)
{
    public double Percentage => TotalFiles > 0
        ? Math.Clamp((double)CompletedFiles / TotalFiles * 100.0, 0, 100)
        : 0;
}

public interface IGitHubStorageService
{
    /// <summary>
    /// 将 GitHub 仓库 archive 目录下的全部壁纸归档数据同步至本地数据库，并实时汇报进度。
    /// </summary>
    /// <returns>本次新写入本地数据库的壁纸总数</returns>
    Task<int> SyncAsync(
        IProgress<ArchiveSyncProgress>? progress = null,
        CancellationToken cancellationToken = default);

    Task RunAsync(
        Action<string> onLoading = null,
        Action onEnded = null,
        Action<Exception> onError = null,
        CancellationToken cancellationToken = default);
}
