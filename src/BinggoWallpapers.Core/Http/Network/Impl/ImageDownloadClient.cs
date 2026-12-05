// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Models;
using Microsoft.Extensions.Logging;

namespace BinggoWallpapers.Core.Http.Network.Impl;

/// <summary>
/// 图片下载客户端实现
/// </summary>
public sealed class ImageDownloadClient(HttpClient httpClient, ILogger<ImageDownloadClient> logger) : IImageDownloadClient
{
    public async Task<string> DownloadImageAsync(
        FileDownloadRequest request,
        IProgress<FileDownloadProgress> progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ImageUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DownloadDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Country);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Date);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Resolution);

        var uri = new Uri(request.ImageUrl);
        var fileName = Path.GetFileName(uri.LocalPath);
        if (string.IsNullOrWhiteSpace(fileName) || !Path.HasExtension(fileName))
        {
            var extension = request.ImageUrl.Contains(".png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";
            fileName = $"{request.Resolution}_wallpaper{extension}";
        }

        ReportProgress(progress, fileName, request.Resolution, DownloadStatus.Waiting, 0, 0, null, 0, null);

        var imagesDir = Path.Combine(request.DownloadDirectory, request.Country, request.Date, HTTPConstants.ImagesSubDirectoryName);
        Directory.CreateDirectory(imagesDir);

        var filePath = Path.Combine(imagesDir, fileName);

        if (File.Exists(filePath))
        {
            var existingInfo = new FileInfo(filePath);
            if (existingInfo.Length > 0)
            {
                logger.LogDebug("图片文件已存在，跳过下载: {FilePath}", filePath);
                ReportProgress(progress, fileName, request.Resolution, DownloadStatus.Completed, 100.0, existingInfo.Length, existingInfo.Length, 0, TimeSpan.Zero);
                return filePath;
            }

            File.Delete(filePath);
        }

        logger.LogInformation("开始下载图片: {Resolution} - {FileName}", request.Resolution, fileName);
        ReportProgress(progress, fileName, request.Resolution, DownloadStatus.InProgress, 0, 0, null, 0, null);

        using var payload = new HttpRequestMessage(HttpMethod.Get, uri);
        payload.Headers.TryAddWithoutValidation("Accept", HTTPConstants.HttpHeaders.AcceptImage);
        payload.Headers.TryAddWithoutValidation("Cache-Control", HTTPConstants.HttpHeaders.CacheControl);

        using var response = await httpClient.SendAsync(payload, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var contentLength = response.Content.Headers.ContentLength;
        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await CopyStreamWithProgressAsync(contentStream, fileStream, fileName, request.Resolution, contentLength, progress, cancellationToken);
                await fileStream.FlushAsync(cancellationToken);
            }

            var downloadedInfo = new FileInfo(tempPath);
            if (downloadedInfo.Length == 0)
            {
                TryDeleteFile(tempPath);
                throw new InvalidDataException($"Downloaded file is empty: {request.ImageUrl}");
            }

            File.Move(tempPath, filePath, overwrite: true);
            ReportProgress(progress, fileName, request.Resolution, DownloadStatus.Completed, 100.0, downloadedInfo.Length, downloadedInfo.Length, 0, TimeSpan.Zero);
            return filePath;
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(tempPath);
            ReportProgress(progress, fileName, request.Resolution, DownloadStatus.Canceled, 0, 0, contentLength, 0, null);
            throw;
        }
        catch (Exception ex)
        {
            TryDeleteFile(tempPath);
            ReportProgress(progress, fileName, request.Resolution, DownloadStatus.Failed, 0, 0, contentLength, 0, null, ex.Message);
            throw;
        }
    }

    private static async Task CopyStreamWithProgressAsync(
        Stream source,
        FileStream destination,
        string fileName,
        string resolution,
        long? totalBytes,
        IProgress<FileDownloadProgress> progressReporter,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        var totalBytesRead = 0L;
        var startTime = DateTime.UtcNow;
        var lastReportTime = startTime;

        int bytesRead;
        while ((bytesRead = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            totalBytesRead += bytesRead;

            var currentTime = DateTime.UtcNow;
            if (currentTime - lastReportTime >= TimeSpan.FromMilliseconds(HTTPConstants.ProgressReportIntervalMs))
            {
                var percentage = totalBytes is > 0 ? (double)totalBytesRead / totalBytes.Value * 100.0 : 0;
                var elapsed = currentTime - startTime;
                var speed = elapsed.TotalSeconds > 0 ? totalBytesRead / elapsed.TotalSeconds : 0;
                TimeSpan? eta = totalBytes.HasValue && speed > 0
                    ? TimeSpan.FromSeconds(Math.Max(0, totalBytes.Value - totalBytesRead) / speed)
                    : null;

                ReportProgress(progressReporter, fileName, resolution, DownloadStatus.InProgress, percentage, totalBytesRead, totalBytes, speed, eta);
                lastReportTime = currentTime;
            }
        }

        var finalPercentage = totalBytes is > 0 ? (double)totalBytesRead / totalBytes.Value * 100.0 : 100.0;
        var finalElapsed = DateTime.UtcNow - startTime;
        var finalSpeed = finalElapsed.TotalSeconds > 0 ? totalBytesRead / finalElapsed.TotalSeconds : 0;
        ReportProgress(progressReporter, fileName, resolution, DownloadStatus.InProgress, finalPercentage, totalBytesRead, totalBytes, finalSpeed, TimeSpan.Zero);
    }

    private static void ReportProgress(
        IProgress<FileDownloadProgress> reporter,
        string fileName,
        string resolution,
        DownloadStatus status,
        double percentage,
        long bytesDownloaded,
        long? totalBytes,
        double bytesPerSecond,
        TimeSpan? eta,
        string errorMessage = null)
    {
        reporter?.Report(new FileDownloadProgress
        {
            FileName = fileName,
            Resolution = resolution,
            Status = status,
            PercentageComplete = percentage,
            BytesDownloaded = bytesDownloaded,
            TotalBytes = totalBytes,
            BytesPerSecond = bytesPerSecond,
            EstimatedTimeRemaining = eta,
            ErrorMessage = errorMessage
        });
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup failures
        }
    }
}
