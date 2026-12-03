// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Network;
using BinggoWallpapers.Core.Http.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core.Http.Services.Impl;

/// <summary>
/// 图片下载服务实现（单例），通过共享信号量控制全局最大并发下载数，并按次解析 HttpClient 作用域。
/// </summary>
public sealed class ImageDownloadService(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<CollectionOptions> options,
    ILogger<ImageDownloadService> logger) : IImageDownloadService, IDisposable
{
    private readonly SemaphoreSlim _downloadSemaphore = new(
        Math.Max(1, options.Value.MaxConcurrentDownloads),
        Math.Max(1, options.Value.MaxConcurrentDownloads));

    public async Task<string> DownloadWallpaperAsync(
        string downloadDirectory,
        string imageUrl,
        string country,
        string date,
        string resolution,
        IProgress<FileDownloadProgress> progress = null,
        CancellationToken cancellationToken = default)
    {
        var acquired = false;
        try
        {
            logger.LogDebug("开始下载壁纸: {Country} - {Date} - {Resolution}", country, date, resolution);

            await _downloadSemaphore.WaitAsync(cancellationToken);
            acquired = true;

            using var scope = serviceScopeFactory.CreateScope();
            var httpClient = scope.ServiceProvider.GetRequiredService<IImageDownloadClient>();

            var request = new FileDownloadRequest(downloadDirectory, imageUrl, country, date, resolution);
            var filePath = await httpClient.DownloadImageAsync(request, progress, cancellationToken);

            if (!string.IsNullOrEmpty(filePath))
            {
                logger.LogInformation("壁纸下载成功: {FilePath}", filePath);
            }
            else
            {
                logger.LogWarning("壁纸下载失败: {ImageUrl}", imageUrl);
            }

            return filePath;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "下载壁纸时发生错误: {ImageUrl}", imageUrl);
            return null;
        }
        finally
        {
            if (acquired)
            {
                _downloadSemaphore.Release();
            }
        }
    }

    public void Dispose() => _downloadSemaphore.Dispose();
}
