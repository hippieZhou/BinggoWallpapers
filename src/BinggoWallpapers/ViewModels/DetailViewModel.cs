// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.ObjectModel;
using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;

namespace BinggoWallpapers.ViewModels;

public partial class DetailViewModel(
    IImageExportService exportService,
    IImageCacheService imageCacheService,
    IDownloadService downloadService,
    IManagementService managementService,
    ILogger<DetailViewModel> logger) : ObservableObject, INavigationAware
{
    [ObservableProperty]
    public partial ObservableCollection<ResolutionInfoDto> SupportedResolutions { get; set; }

    [ObservableProperty]
    public partial CanvasBitmap WallpaperImage { get; set; }

    [ObservableProperty]
    public partial WallpaperInfoDto Wallpaper { get; set; }

    [ObservableProperty]
    public partial float Exposure { get; set; } = 0;

    [ObservableProperty]
    public partial float Temperature { get; set; } = 0;

    [ObservableProperty]
    public partial float Tint { get; set; } = 0;

    [ObservableProperty]
    public partial float Contrast { get; set; } = 0;

    [ObservableProperty]
    public partial float Saturation { get; set; } = 1;

    [ObservableProperty]
    public partial float Blur { get; set; } = 0;

    [ObservableProperty]
    public partial float PixelScale { get; set; } = 1;

    [ObservableProperty]
    public partial float CornerRadius { get; set; } = 0;

    [ObservableProperty]
    public partial bool IsInitialized { get; set; }

    [ObservableProperty]
    public partial bool IsExporting { get; set; }

    [ObservableProperty]
    public partial bool EditMode { get; set; }

    private bool _disposeImageAfterExport;

    public void OnNavigatedFrom()
    {
        CreateResourcesCommand.Cancel();
        LoadedCommand.Cancel();
        ExportWallpaperCommand.Cancel();

        IsInitialized = false;
        Wallpaper = null;

        if (IsExporting)
        {
            _disposeImageAfterExport = true;
            return;
        }

        var imageToDispose = WallpaperImage;
        WallpaperImage = null;
        imageToDispose?.Dispose();
    }

    public void OnNavigatedTo(object parameter)
    {
        if (parameter is WallpaperInfoDto wallpaper)
        {
            Wallpaper = wallpaper;
            logger.LogInformation("导航到壁纸详情页: {Title}", wallpaper.Title);
        }
        else
        {
            logger.LogWarning("导航到壁纸详情页时参数无效");
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task OnLoaded(CancellationToken cancellationToken = default)
    {
        if (SupportedResolutions is { Count: > 0 })
        {
            return;
        }

        try
        {
            var resolutions = await managementService.GetSupportedResolutionsAsync(cancellationToken);
            SupportedResolutions = new ObservableCollection<ResolutionInfoDto>(resolutions);
        }
        catch (OperationCanceledException)
        {
            // Ignored
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "加载支持的分辨率列表失败");
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task OnCreateResources(ICanvasResourceCreator resourceCreator, CancellationToken cancellationToken = default)
    {
        if (resourceCreator is null || Wallpaper is null)
        {
            return;
        }

        try
        {
            IsInitialized = false;
            logger.LogInformation("开始加载壁纸预览: {Title}", Wallpaper.Title);

            var bitmap = await LoadImageAsync(Wallpaper.Url, resourceCreator, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                bitmap?.Dispose();
                return;
            }

            var oldImage = WallpaperImage;
            WallpaperImage = bitmap;
            oldImage?.Dispose();
            IsInitialized = bitmap is not null;
        }
        catch (Exception ex)
        {
            IsInitialized = false;
            logger.LogError(ex, "加载壁纸预览失败");
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task OnDownloadWallpaper(ResolutionInfoDto resolution, CancellationToken cancellation = default)
    {
        if (Wallpaper == null)
        {
            return;
        }

        try
        {
            logger.LogInformation("开始后台下载壁纸: {Title}", Wallpaper.Title);
            var downloadId = await downloadService.DownloadAsync(Wallpaper, resolution, cancellation);
            logger.LogInformation("后台下载壁纸的任务ID: {DownloadId}", downloadId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "开始后台下载壁纸失败");
        }
    }

    [RelayCommand]
    private void OnResetEffects()
    {
        Exposure = Blur = Tint = Temperature = Contrast = 0;
        Saturation = PixelScale = 1;
        CornerRadius = 0;
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task OnExportWallpaper(CancellationToken cancellationToken = default)
    {
        if (Wallpaper == null || WallpaperImage == null)
        {
            return;
        }

        try
        {
            IsExporting = true;
            await exportService.ExportWallpaperAsync(
                WallpaperImage,
                (contrast: Contrast,
                 exposure: Exposure,
                 tint: Tint,
                 temperature: Temperature,
                 saturation: Saturation,
                 blur: Blur,
                 pixelScale: PixelScale),
                CornerRadius,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "导出壁纸失败");
        }
        finally
        {
            IsExporting = false;
            if (_disposeImageAfterExport)
            {
                _disposeImageAfterExport = false;
                var imageToDispose = WallpaperImage;
                WallpaperImage = null;
                imageToDispose?.Dispose();
            }
        }
    }

    private async Task<CanvasBitmap?> LoadImageAsync(string uri, ICanvasResourceCreator resourceCreator, CancellationToken cancellationToken)
    {
        try
        {
            var cachedPath = await imageCacheService.GetFileFromCacheAsync(uri, cancellationToken);
            if (cancellationToken.IsCancellationRequested || string.IsNullOrEmpty(cachedPath))
            {
                return null;
            }

            return await CanvasBitmap.LoadAsync(resourceCreator, cachedPath);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "加载图片失败");
            return null;
        }
    }
}
