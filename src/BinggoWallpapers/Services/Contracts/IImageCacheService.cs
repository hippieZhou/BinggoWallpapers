// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.UI.Xaml.Media.Imaging;

namespace BinggoWallpapers.Services.Contracts;

/// <summary>
/// Two-tier (in-memory LRU + local disk) wallpaper image cache service inspired by Windows Community Toolkit ImageCache.
/// </summary>
public interface IImageCacheService
{
    /// <summary>
    /// Local directory storing cached wallpaper image files.
    /// </summary>
    string CacheDirectory { get; }

    /// <summary>
    /// Returns the total size in bytes of all cached files currently stored on disk.
    /// </summary>
    long GetCacheSizeInBytes();

    /// <summary>
    /// Synchronously retrieves a cached <see cref="BitmapImage"/> from memory if available.
    /// </summary>
    BitmapImage? TryGetFromMemoryCache(string? imageUrl);

    /// <summary>
    /// Loads a <see cref="BitmapImage"/> from memory cache, disk cache, or network (populating both caches).
    /// Must be called on the UI thread.
    /// </summary>
    Task<BitmapImage?> GetFromCacheAsync(string? imageUrl, bool throwOnError = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ensures the image is cached on local disk and returns its local file path (for Win2D / CanvasBitmap reuse).
    /// </summary>
    Task<string?> GetFileFromCacheAsync(string? imageUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all cached files, or only files older than <paramref name="duration"/> when specified.
    /// </summary>
    Task ClearAsync(TimeSpan? duration = null, CancellationToken cancellationToken = default);
}
