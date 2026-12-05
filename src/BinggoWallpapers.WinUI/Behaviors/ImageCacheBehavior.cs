// Copyright (c) hippieZhou. All rights reserved.

using System.Runtime.CompilerServices;
using BinggoWallpapers.WinUI.Services;
using Microsoft.UI.Xaml;
using ImageExControl = ImageEx.ImageEx;

namespace BinggoWallpapers.WinUI.Behaviors;

public static class ImageCacheBehavior
{
    private static readonly ConditionalWeakTable<ImageExControl, CancellationTokenSource> PendingRequests = [];

    public static readonly DependencyProperty SourceProperty = DependencyProperty.RegisterAttached(
        "Source",
        typeof(string),
        typeof(ImageCacheBehavior),
        new PropertyMetadata(null, OnSourceChanged));

    public static string? GetSource(DependencyObject obj) => (string?)obj.GetValue(SourceProperty);

    public static void SetSource(DependencyObject obj, string? value) => obj.SetValue(SourceProperty, value);

    private static async void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ImageExControl imageEx)
        {
            return;
        }

        // Only cancel previous CTS here; its own finally block is responsible for disposing it
        if (PendingRequests.TryGetValue(imageEx, out var previousCts))
        {
            PendingRequests.Remove(imageEx);
            previousCts.Cancel();
        }

        var url = e.NewValue as string;
        if (string.IsNullOrWhiteSpace(url))
        {
            imageEx.Source = null;
            return;
        }

        var cacheService = App.GetService<IImageCacheService>();

        // Synchronous 0ms fast-path when decoded BitmapImage is already in memory cache
        var memoryImage = cacheService.TryGetFromMemoryCache(url);
        if (memoryImage is not null)
        {
            imageEx.Source = memoryImage;
            return;
        }

        // Clear stale image when container is recycled while new image loads
        imageEx.Source = null;

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        PendingRequests.AddOrUpdate(imageEx, cts);

        try
        {
            var bitmap = await cacheService.GetFromCacheAsync(url, throwOnError: false, token);
            if (token.IsCancellationRequested || !string.Equals(GetSource(imageEx), url, StringComparison.Ordinal))
            {
                return;
            }

            imageEx.Source = bitmap;
        }
        catch (OperationCanceledException)
        {
            // Ignored when container is recycled or unloaded
        }
        finally
        {
            if (PendingRequests.TryGetValue(imageEx, out var current) && ReferenceEquals(current, cts))
            {
                PendingRequests.Remove(imageEx);
            }

            cts.Dispose();
        }
    }
}
