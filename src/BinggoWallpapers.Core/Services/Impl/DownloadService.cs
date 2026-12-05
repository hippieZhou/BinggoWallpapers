// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Globalization;
using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Helpers;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Services;
using Microsoft.Extensions.Logging;

namespace BinggoWallpapers.Core.Services.Impl;

/// <summary>
/// 壁纸下载队列管理与执行服务
/// </summary>
public class DownloadService(
    IManagementService managementService,
    IImageDownloadService imageDownloadService,
    ILogger<DownloadService> logger) : IDownloadService
{
    private readonly ConcurrentDictionary<Guid, DownloadInfoDto> _downloadQueue = new();
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _downloadCancellations = new();
    private readonly ConcurrentDictionary<(Guid WallpaperId, ResolutionCode ResolutionCode), Guid> _downloadIndex = new();
    private readonly Lock _cancellationLock = new();

    public event EventHandler<DownloadProgressEventArgs> DownloadProgressUpdated;

    public event EventHandler<DownloadStatusEventArgs> DownloadStatusChanged;

    public string DownloadPath { get; private set; }

    public Task SetRequestedDownloadPathAsync(string downloadPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(downloadPath);

        var fullPath = Path.GetFullPath(downloadPath);
        Directory.CreateDirectory(fullPath);

        DownloadPath = fullPath;
        logger.LogInformation("设置下载路径: {Path}", DownloadPath);
        return Task.CompletedTask;
    }

    public IReadOnlyList<DownloadInfoDto> GetAllDownloads() =>
        _downloadQueue.Values.OrderByDescending(d => d.StartTime).ToList().AsReadOnly();

    public DownloadInfoDto GetDownloadById(Guid downloadId) =>
        _downloadQueue.TryGetValue(downloadId, out var download) ? download : null;

    public Task<Guid> DownloadAsync(
        WallpaperInfoDto wallpaper,
        ResolutionInfoDto resolution,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(wallpaper);
        ArgumentNullException.ThrowIfNull(resolution);

        if (string.IsNullOrWhiteSpace(DownloadPath))
        {
            throw new InvalidOperationException("DownloadPath has not been initialized.");
        }

        var indexKey = (wallpaper.Id, resolution.Code);

        if (_downloadIndex.TryGetValue(indexKey, out var existingDownloadId))
        {
            if (_downloadQueue.TryGetValue(existingDownloadId, out var existingDownload) &&
                existingDownload.Status is DownloadStatus.Waiting or DownloadStatus.InProgress)
            {
                logger.LogInformation("壁纸已在下载队列中，返回现有任务: {Title}", wallpaper.Title);
                return Task.FromResult(existingDownloadId);
            }

            _downloadIndex.TryRemove(indexKey, out _);
        }

        var downloadInfo = new DownloadInfoDto
        {
            DownloadId = Guid.NewGuid(),
            Wallpaper = wallpaper,
            Resolution = resolution,
            Status = DownloadStatus.Waiting,
            StartTime = DateTimeProvider.GetUtcNow().DateTime
        };

        var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _downloadQueue[downloadInfo.DownloadId] = downloadInfo;
        _downloadIndex[indexKey] = downloadInfo.DownloadId;
        _downloadCancellations[downloadInfo.DownloadId] = linkedCts;

        logger.LogInformation("添加下载任务: {Title} - {Resolution}", wallpaper.Title, resolution.Name);

        _ = Task.Run(() => PerformDownloadAsync(downloadInfo, linkedCts));
        return Task.FromResult(downloadInfo.DownloadId);
    }

    public Task CancelDownloadAsync(Guid downloadId, CancellationToken cancellationToken = default)
    {
        TryCancelToken(downloadId);

        if (_downloadQueue.TryGetValue(downloadId, out var download) &&
            download.Status is DownloadStatus.Waiting or DownloadStatus.InProgress)
        {
            var oldStatus = download.Status;
            download.Status = DownloadStatus.Canceled;
            download.CompletedTime = DateTimeProvider.GetUtcNow().DateTime;
            OnDownloadStatusChanged(downloadId, oldStatus, download.Status, download);
        }

        return Task.CompletedTask;
    }

    public Task ClearDownloadQueueAsync(CancellationToken cancellationToken = default)
    {
        var count = _downloadQueue.Count;
        foreach (var id in _downloadCancellations.Keys.ToArray())
        {
            TryCancelToken(id);
        }

        _downloadQueue.Clear();
        _downloadIndex.Clear();

        logger.LogInformation("清理下载队列: 移除 {Count} 项", count);
        return Task.CompletedTask;
    }

    public Task DeleteDownloadAsync(Guid downloadId, CancellationToken cancellationToken = default)
    {
        TryCancelToken(downloadId);

        if (_downloadQueue.TryRemove(downloadId, out var download))
        {
            var indexKey = (download.Wallpaper.Id, download.Resolution.Code);
            _downloadIndex.TryRemove(indexKey, out _);
            logger.LogInformation("删除下载任务: {DownloadId} - {Title}", downloadId, download.Wallpaper.Title);
        }

        return Task.CompletedTask;
    }

    private async Task PerformDownloadAsync(DownloadInfoDto downloadInfo, CancellationTokenSource cts)
    {
        try
        {
            cts.Token.ThrowIfCancellationRequested();

            var oldStatus = downloadInfo.Status;
            downloadInfo.Status = DownloadStatus.InProgress;
            OnDownloadStatusChanged(downloadInfo.DownloadId, oldStatus, downloadInfo.Status, downloadInfo);
            OnDownloadProgressUpdated(downloadInfo);

            var imageUrl = await GetImageUrlAsync(downloadInfo.Wallpaper, downloadInfo.Resolution, cts.Token);
            if (string.IsNullOrEmpty(imageUrl))
            {
                throw new InvalidOperationException($"无法找到分辨率 {downloadInfo.Resolution.Name} 对应的壁纸 URL: {downloadInfo.Wallpaper.Title}");
            }

            var country = downloadInfo.Wallpaper.Market?.Code.ToString() ?? "Unknown";
            var date = downloadInfo.Wallpaper.Startdate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                ?? downloadInfo.Wallpaper.Fullstartdate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                ?? throw new InvalidOperationException($"壁纸缺少日期信息: {downloadInfo.Wallpaper.Title}");

            var fileProgress = new Progress<FileDownloadProgress>(progress =>
            {
                UpdateDownloadProgress(downloadInfo, progress);
                OnDownloadProgressUpdated(downloadInfo);
            });

            var filePath = await imageDownloadService.DownloadWallpaperAsync(
                DownloadPath,
                imageUrl,
                country,
                date,
                downloadInfo.Resolution.Name,
                fileProgress,
                cts.Token);

            if (string.IsNullOrEmpty(filePath))
            {
                throw new InvalidOperationException("下载返回空文件路径");
            }

            var completedOldStatus = downloadInfo.Status;
            downloadInfo.Status = DownloadStatus.Completed;
            downloadInfo.FilePath = filePath;
            downloadInfo.ProgressPercentage = 100;
            downloadInfo.ErrorMessage = null;
            downloadInfo.CompletedTime = DateTimeProvider.GetUtcNow().DateTime;
            OnDownloadStatusChanged(downloadInfo.DownloadId, completedOldStatus, downloadInfo.Status, downloadInfo);
        }
        catch (OperationCanceledException)
        {
            if (downloadInfo.Status != DownloadStatus.Canceled)
            {
                var cancelledOldStatus = downloadInfo.Status;
                downloadInfo.Status = DownloadStatus.Canceled;
                downloadInfo.CompletedTime = DateTimeProvider.GetUtcNow().DateTime;
                OnDownloadStatusChanged(downloadInfo.DownloadId, cancelledOldStatus, downloadInfo.Status, downloadInfo);
            }

            logger.LogInformation("下载被取消: {Title}", downloadInfo.Wallpaper.Title);
        }
        catch (Exception ex)
        {
            var failedOldStatus = downloadInfo.Status;
            downloadInfo.Status = DownloadStatus.Failed;
            downloadInfo.ErrorMessage = ex.Message;
            downloadInfo.CompletedTime = DateTimeProvider.GetUtcNow().DateTime;
            OnDownloadStatusChanged(downloadInfo.DownloadId, failedOldStatus, downloadInfo.Status, downloadInfo);

            logger.LogError(ex, "下载壁纸失败: {Title}", downloadInfo.Wallpaper.Title);
        }
        finally
        {
            OnDownloadProgressUpdated(downloadInfo);

            lock (_cancellationLock)
            {
                _downloadCancellations.TryRemove(downloadInfo.DownloadId, out _);
                cts.Dispose();
            }

            if (downloadInfo.Status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Canceled)
            {
                var indexKey = (downloadInfo.Wallpaper.Id, downloadInfo.Resolution.Code);
                _downloadIndex.TryRemove(indexKey, out _);
            }
        }
    }

    private void TryCancelToken(Guid downloadId)
    {
        lock (_cancellationLock)
        {
            if (_downloadCancellations.TryGetValue(downloadId, out var cts))
            {
                cts.Cancel();
            }
        }
    }

    private static void UpdateDownloadProgress(DownloadInfoDto downloadInfo, FileDownloadProgress progress)
    {
        downloadInfo.ProgressPercentage = progress.PercentageComplete;
        downloadInfo.BytesDownloaded = progress.BytesDownloaded;
        downloadInfo.TotalBytes = progress.TotalBytes ?? 0L;
        downloadInfo.DownloadSpeed = progress.BytesPerSecond;
        downloadInfo.EstimatedTimeRemaining = progress.EstimatedTimeRemaining ?? TimeSpan.Zero;
        downloadInfo.ErrorMessage = progress.ErrorMessage;
    }

    protected virtual async Task<string> GetImageUrlAsync(
        WallpaperInfoDto wallpaper,
        ResolutionInfoDto resolution,
        CancellationToken cancellationToken = default)
    {
        var detailsJson = await managementService.GetMoreDetailsAsync(wallpaper.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(detailsJson))
        {
            return string.Empty;
        }

        var storage = Json.ToObject<WallpaperInfoStorage>(detailsJson);
        return storage?.ImageResolutions?
            .FirstOrDefault(x => x.Resolution == resolution.Code)?.Url ?? string.Empty;
    }

    private void OnDownloadProgressUpdated(DownloadInfoDto downloadInfo) =>
        DownloadProgressUpdated?.Invoke(this, new DownloadProgressEventArgs(downloadInfo));

    private void OnDownloadStatusChanged(
        Guid downloadId,
        DownloadStatus oldStatus,
        DownloadStatus newStatus,
        DownloadInfoDto downloadInfo) =>
        DownloadStatusChanged?.Invoke(this, new DownloadStatusEventArgs(downloadId, oldStatus, newStatus, downloadInfo));
}
