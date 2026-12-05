// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using BinggoWallpapers.WinUI.Helpers;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml.Media.Imaging;

namespace BinggoWallpapers.WinUI.Services.Impl;

public sealed class ImageCacheService : IImageCacheService
{
    private const string CacheFolderName = "Wallpapers";
    private const string HttpClientName = "ImageCache";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ImageCacheService> _logger;
    private readonly string _cacheDirectory;
    private readonly ConcurrentDictionary<string, Task<string?>> _inFlightDownloads = new(StringComparer.OrdinalIgnoreCase);

    // Bounded LRU in-memory cache for decoded BitmapImage instances (accessed under _memoryLock)
    private readonly Lock _memoryLock = new();
    private readonly Dictionary<string, LinkedListNode<(string Key, BitmapImage Image)>> _memoryCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly LinkedList<(string Key, BitmapImage Image)> _memoryLru = new();

    public string CacheDirectory => _cacheDirectory;

    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromDays(7);

    public int MaxMemoryCacheCount { get; set; } = 64;

    public int RetryCount { get; set; } = 2;

    public ImageCacheService(IHttpClientFactory httpClientFactory, ILogger<ImageCacheService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _cacheDirectory = Path.Combine(RuntimeHelper.GetAppCachePath(), CacheFolderName);
        Directory.CreateDirectory(_cacheDirectory);

        // Lazily prune expired disk entries in the background on startup
        _ = ClearAsync(CacheDuration);
    }

    public long GetCacheSizeInBytes()
    {
        if (!Directory.Exists(_cacheDirectory))
        {
            return 0;
        }

        long totalBytes = 0;
        foreach (var filePath in Directory.EnumerateFiles(_cacheDirectory))
        {
            try
            {
                totalBytes += new FileInfo(filePath).Length;
            }
            catch
            {
                // Ignore transient file access errors
            }
        }

        return totalBytes;
    }

    public BitmapImage? TryGetFromMemoryCache(string? imageUrl)
    {
        if (MaxMemoryCacheCount <= 0 || !TryNormalizeHttpUri(imageUrl, out var uri))
        {
            return null;
        }

        var key = uri.AbsoluteUri;
        lock (_memoryLock)
        {
            if (_memoryCache.TryGetValue(key, out var node))
            {
                _memoryLru.Remove(node);
                _memoryLru.AddFirst(node);
                return node.Value.Image;
            }
        }

        return null;
    }

    public async Task<BitmapImage?> GetFromCacheAsync(string? imageUrl, bool throwOnError = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        var cachedBitmap = TryGetFromMemoryCache(imageUrl);
        if (cachedBitmap is not null)
        {
            return cachedBitmap;
        }

        try
        {
            var localPath = await GetFileFromCacheAsync(imageUrl, cancellationToken);
            if (cancellationToken.IsCancellationRequested || string.IsNullOrEmpty(localPath))
            {
                return null;
            }

            var bitmap = new BitmapImage(new Uri(localPath));

            if (MaxMemoryCacheCount > 0 && TryNormalizeHttpUri(imageUrl, out var uri))
            {
                AddToMemoryCache(uri.AbsoluteUri, bitmap);
            }

            return bitmap;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "从缓存加载 BitmapImage 失败: {Url}", imageUrl);
            if (throwOnError)
            {
                throw;
            }

            return null;
        }
    }

    public async Task<string?> GetFileFromCacheAsync(string? imageUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        if (File.Exists(imageUrl))
        {
            return imageUrl;
        }

        if (!TryNormalizeHttpUri(imageUrl, out var uri))
        {
            return null;
        }

        var cachePath = GetCacheFilePath(uri);
        if (IsValidAndFreshCacheFile(cachePath))
        {
            return cachePath;
        }

        // Deduplicate concurrent downloads for the same URL (e.g. HomePage card -> DetailPage)
        var downloadTask = _inFlightDownloads.GetOrAdd(
            cachePath,
            _ => DownloadToCacheWithRetryAsync(uri, cachePath));

        try
        {
            return await downloadTask.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
    }

    public async Task PreCacheAsync(string? imageUrl, bool storeToMemoryCache = false, CancellationToken cancellationToken = default)
    {
        if (storeToMemoryCache)
        {
            _ = await GetFromCacheAsync(imageUrl, throwOnError: false, cancellationToken);
            return;
        }

        _ = await GetFileFromCacheAsync(imageUrl, cancellationToken).ConfigureAwait(false);
    }

    public Task ClearAsync(TimeSpan? duration = null, CancellationToken cancellationToken = default)
    {
        if (duration is null)
        {
            lock (_memoryLock)
            {
                _memoryCache.Clear();
                _memoryLru.Clear();
            }
        }

        return Task.Run(() =>
        {
            if (!Directory.Exists(_cacheDirectory))
            {
                return;
            }

            var expirationThreshold = duration.HasValue ? DateTime.UtcNow - duration.Value : (DateTime?)null;

            foreach (var filePath in Directory.EnumerateFiles(_cacheDirectory))
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (expirationThreshold is null || File.GetLastWriteTimeUtc(filePath) < expirationThreshold.Value)
                    {
                        File.Delete(filePath);
                    }
                }
                catch
                {
                    // Ignore files currently locked by active readers
                }
            }
        }, cancellationToken);
    }

    public Task RemoveAsync(IEnumerable<string> imageUrls, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(imageUrls);

        return Task.Run(() =>
        {
            foreach (var imageUrl in imageUrls)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!TryNormalizeHttpUri(imageUrl, out var uri))
                {
                    continue;
                }

                RemoveFromMemoryCache(uri.AbsoluteUri);
                TryDeleteFile(GetCacheFilePath(uri));
            }
        }, cancellationToken);
    }

    private void AddToMemoryCache(string key, BitmapImage bitmap)
    {
        lock (_memoryLock)
        {
            if (_memoryCache.TryGetValue(key, out var existingNode))
            {
                _memoryLru.Remove(existingNode);
                _memoryCache.Remove(key);
            }

            var newNode = _memoryLru.AddFirst((key, bitmap));
            _memoryCache[key] = newNode;

            while (_memoryCache.Count > MaxMemoryCacheCount && _memoryLru.Last is { } oldest)
            {
                _memoryLru.RemoveLast();
                _memoryCache.Remove(oldest.Value.Key);
            }
        }
    }

    private void RemoveFromMemoryCache(string key)
    {
        lock (_memoryLock)
        {
            if (_memoryCache.TryGetValue(key, out var node))
            {
                _memoryLru.Remove(node);
                _memoryCache.Remove(key);
            }
        }
    }

    private async Task<string?> DownloadToCacheWithRetryAsync(Uri uri, string cachePath)
    {
        var maxAttempts = Math.Max(1, RetryCount + 1);

        try
        {
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                var tempPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";

                try
                {
                    var client = _httpClientFactory.CreateClient(HttpClientName);
                    using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();

                    Directory.CreateDirectory(_cacheDirectory);

                    await using (var sourceStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    await using (var targetStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                    {
                        await sourceStream.CopyToAsync(targetStream).ConfigureAwait(false);
                    }

                    File.Move(tempPath, cachePath, overwrite: true);
                    return cachePath;
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    TryDeleteFile(tempPath);
                    _logger.LogDebug(ex, "缓存壁纸图片第 {Attempt} 次尝试失败，准备重试: {Url}", attempt, uri);
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt)).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    TryDeleteFile(tempPath);
                    _logger.LogWarning(ex, "缓存壁纸图片失败: {Url}", uri);
                    return null;
                }
            }

            return null;
        }
        finally
        {
            _inFlightDownloads.TryRemove(cachePath, out _);
        }
    }

    private string GetCacheFilePath(Uri uri)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri));
        var hash = Convert.ToHexStringLower(hashBytes);

        var extension = Path.GetExtension(uri.AbsolutePath);
        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 8)
        {
            extension = ".jpg";
        }

        return Path.Combine(_cacheDirectory, $"{hash}{extension}");
    }

    private bool IsValidAndFreshCacheFile(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            var info = new FileInfo(path);
            if (info.Length <= 0)
            {
                return false;
            }

            if (CacheDuration > TimeSpan.Zero && DateTime.UtcNow - info.LastWriteTimeUtc > CacheDuration)
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryNormalizeHttpUri(string? imageUrl, out Uri uri)
    {
        if (!string.IsNullOrWhiteSpace(imageUrl) &&
            Uri.TryCreate(imageUrl, UriKind.Absolute, out uri!) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return true;
        }

        uri = null!;
        return false;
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
