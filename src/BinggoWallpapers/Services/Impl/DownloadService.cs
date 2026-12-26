// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Globalization;
using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Infrastructure.Network;
using BinggoWallpapers.Models;
using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Models.Enums;
using BinggoWallpapers.Services.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BinggoWallpapers.Services.Impl;

/// <summary>
/// 壁纸下载队列管理与执行服务
/// </summary>
public sealed class DownloadService(
    IManagementService managementService,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<DownloadService> logger) : IDownloadService, IDisposable
{
    private const int MaxConcurrentDownloads = 5;

    private readonly ConcurrentDictionary<Guid, DownloadInfoDto> _downloadQueue = new();
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _downloadCancellations = new();
    private readonly Dictionary<(Guid WallpaperId, ResolutionCode ResolutionCode), Guid> _downloadIndex = [];
    private readonly SemaphoreSlim _concurrencySemaphore = new(MaxConcurrentDownloads, MaxConcurrentDownloads);
    private readonly Lock _stateLock = new();
    private string _downloadPath;
    private bool _disposed;

    public event EventHandler<DownloadProgressEventArgs> DownloadProgressUpdated;

    public event EventHandler<DownloadStatusEventArgs> DownloadStatusChanged;

    public Task SetRequestedDownloadPathAsync(string downloadPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(downloadPath);

        var fullPath = Path.GetFullPath(downloadPath);
        Directory.CreateDirectory(fullPath);

        _downloadPath = fullPath;
        logger.LogInformation("设置下载路径: {Path}", _downloadPath);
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
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(wallpaper);
        ArgumentNullException.ThrowIfNull(resolution);

        var downloadPath = _downloadPath;
        if (string.IsNullOrWhiteSpace(downloadPath))
        {
            throw new InvalidOperationException("DownloadPath has not been initialized.");
        }

        var indexKey = (wallpaper.Id, resolution.Code);
        DownloadInfoDto downloadInfo;
        CancellationTokenSource linkedCts;

        lock (_stateLock)
        {
            if (_downloadIndex.TryGetValue(indexKey, out var existingDownloadId))
            {
                if (_downloadQueue.TryGetValue(existingDownloadId, out var existingDownload) &&
                    existingDownload.Status is DownloadStatus.Waiting or DownloadStatus.InProgress)
                {
                    logger.LogInformation("壁纸已在下载队列中，返回现有任务: {Title}", wallpaper.Title);
                    return Task.FromResult(existingDownloadId);
                }

                _downloadIndex.Remove(indexKey);
            }

            downloadInfo = new DownloadInfoDto
            {
                DownloadId = Guid.NewGuid(),
                Wallpaper = wallpaper,
                Resolution = resolution,
                Status = DownloadStatus.Waiting,
                StartTime = DateTime.UtcNow
            };

            linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _downloadQueue[downloadInfo.DownloadId] = downloadInfo;
            _downloadIndex[indexKey] = downloadInfo.DownloadId;
            _downloadCancellations[downloadInfo.DownloadId] = linkedCts;
        }

        logger.LogInformation("添加下载任务: {Title} - {Resolution}", wallpaper.Title, resolution.Name);

        _ = Task.Run(() => PerformDownloadAsync(downloadInfo, downloadPath, linkedCts));
        return Task.FromResult(downloadInfo.DownloadId);
    }

    public Task CancelDownloadAsync(Guid downloadId, CancellationToken cancellationToken = default)
    {
        TryCancelToken(downloadId);

        DownloadInfoDto canceledDownload = null;
        var oldStatus = DownloadStatus.Waiting;

        lock (_stateLock)
        {
            if (_downloadQueue.TryGetValue(downloadId, out var download) &&
                download.Status is DownloadStatus.Waiting or DownloadStatus.InProgress)
            {
                oldStatus = download.Status;
                download.Status = DownloadStatus.Canceled;
                download.CompletedTime = DateTime.UtcNow;
                canceledDownload = download;
            }
        }

        if (canceledDownload is not null)
        {
            OnDownloadStatusChanged(downloadId, oldStatus, DownloadStatus.Canceled, canceledDownload);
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

        lock (_stateLock)
        {
            _downloadQueue.Clear();
            _downloadIndex.Clear();
        }

        logger.LogInformation("清理下载队列: 移除 {Count} 项", count);
        return Task.CompletedTask;
    }

    public Task DeleteDownloadAsync(Guid downloadId, CancellationToken cancellationToken = default)
    {
        TryCancelToken(downloadId);

        lock (_stateLock)
        {
            if (_downloadQueue.TryRemove(downloadId, out var download))
            {
                var indexKey = (download.Wallpaper.Id, download.Resolution.Code);
                _downloadIndex.Remove(indexKey);
                logger.LogInformation("删除下载任务: {DownloadId} - {Title}", downloadId, download.Wallpaper.Title);
            }
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var id in _downloadCancellations.Keys.ToArray())
        {
            TryCancelToken(id);
        }

        _concurrencySemaphore.Dispose();
    }

    private async Task PerformDownloadAsync(DownloadInfoDto downloadInfo, string downloadPath, CancellationTokenSource cts)
    {
        var semaphoreAcquired = false;

        try
        {
            await _concurrencySemaphore.WaitAsync(cts.Token).ConfigureAwait(false);
            semaphoreAcquired = true;
            cts.Token.ThrowIfCancellationRequested();

            DownloadStatus oldStatus;
            lock (_stateLock)
            {
                if (downloadInfo.Status == DownloadStatus.Canceled)
                {
                    return;
                }

                oldStatus = downloadInfo.Status;
                downloadInfo.Status = DownloadStatus.InProgress;
            }

            OnDownloadStatusChanged(downloadInfo.DownloadId, oldStatus, DownloadStatus.InProgress, downloadInfo);
            OnDownloadProgressUpdated(downloadInfo);

            var imageUrl = await GetImageUrlAsync(downloadInfo.Wallpaper, downloadInfo.Resolution, cts.Token).ConfigureAwait(false);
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

            var request = new FileDownloadRequest(
                downloadPath,
                imageUrl,
                country,
                date,
                downloadInfo.Resolution.Name);

            string filePath;
            using (var scope = serviceScopeFactory.CreateScope())
            {
                var client = scope.ServiceProvider.GetRequiredService<IImageDownloadClient>();
                filePath = await client.DownloadImageAsync(request, fileProgress, cts.Token).ConfigureAwait(false);
            }

            if (string.IsNullOrEmpty(filePath))
            {
                throw new InvalidOperationException("下载返回空文件路径");
            }

            DownloadStatus completedOldStatus;
            lock (_stateLock)
            {
                completedOldStatus = downloadInfo.Status;
                downloadInfo.Status = DownloadStatus.Completed;
                downloadInfo.FilePath = filePath;
                downloadInfo.ProgressPercentage = 100;
                downloadInfo.ErrorMessage = null;
                downloadInfo.CompletedTime = DateTime.UtcNow;
            }

            OnDownloadStatusChanged(downloadInfo.DownloadId, completedOldStatus, DownloadStatus.Completed, downloadInfo);
        }
        catch (OperationCanceledException)
        {
            var notifyCanceled = false;
            var cancelledOldStatus = DownloadStatus.Waiting;

            lock (_stateLock)
            {
                if (downloadInfo.Status != DownloadStatus.Canceled)
                {
                    cancelledOldStatus = downloadInfo.Status;
                    downloadInfo.Status = DownloadStatus.Canceled;
                    downloadInfo.CompletedTime = DateTime.UtcNow;
                    notifyCanceled = true;
                }
            }

            if (notifyCanceled)
            {
                OnDownloadStatusChanged(downloadInfo.DownloadId, cancelledOldStatus, DownloadStatus.Canceled, downloadInfo);
            }

            logger.LogInformation("下载被取消: {Title}", downloadInfo.Wallpaper.Title);
        }
        catch (Exception ex)
        {
            DownloadStatus failedOldStatus;
            lock (_stateLock)
            {
                failedOldStatus = downloadInfo.Status;
                downloadInfo.Status = DownloadStatus.Failed;
                downloadInfo.ErrorMessage = ex.Message;
                downloadInfo.CompletedTime = DateTime.UtcNow;
            }

            OnDownloadStatusChanged(downloadInfo.DownloadId, failedOldStatus, DownloadStatus.Failed, downloadInfo);
            logger.LogError(ex, "下载壁纸失败: {Title}", downloadInfo.Wallpaper.Title);
        }
        finally
        {
            if (semaphoreAcquired && !_disposed)
            {
                _concurrencySemaphore.Release();
            }

            OnDownloadProgressUpdated(downloadInfo);

            lock (_stateLock)
            {
                _downloadCancellations.TryRemove(downloadInfo.DownloadId, out _);
                cts.Dispose();

                if (downloadInfo.Status is DownloadStatus.Completed or DownloadStatus.Failed or DownloadStatus.Canceled)
                {
                    var indexKey = (downloadInfo.Wallpaper.Id, downloadInfo.Resolution.Code);
                    _downloadIndex.Remove(indexKey);
                }
            }
        }
    }

    private void TryCancelToken(Guid downloadId)
    {
        lock (_stateLock)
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

    private async Task<string> GetImageUrlAsync(
        WallpaperInfoDto wallpaper,
        ResolutionInfoDto resolution,
        CancellationToken cancellationToken = default)
    {
        var detailsJson = await managementService.GetMoreDetailsAsync(wallpaper.Id, cancellationToken).ConfigureAwait(false);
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
