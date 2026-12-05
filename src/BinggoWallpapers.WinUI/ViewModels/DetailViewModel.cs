// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.ObjectModel;
using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Services;
using BinggoWallpapers.WinUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;

namespace BinggoWallpapers.WinUI.ViewModels;

public partial class DetailViewModel(
    IImageExportService exportService,
    IImageCacheService imageCacheService,
    IDownloadService downloadService,
    IManagementService managementService,
    ILogger<DetailViewModel> logger) : ObservableRecipient, INavigationAware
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
    public partial bool IsDownloading { get; set; }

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
            logger.LogInformation($"导航到壁纸详情页: {wallpaper.Title}");
        }
        else
        {
            logger.LogWarning("导航到壁纸详情页时参数无效");
        }
    }

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private async Task OnLoaded(CancellationToken cancellationToken = default)
    {
        if (SupportedResolutions is not null && SupportedResolutions.Any())
        {
            return;
        }

        var resultions = await managementService.GetSupportedResolutionsAsync(cancellationToken);
        SupportedResolutions = new ObservableCollection<ResolutionInfoDto>(resultions);
    }

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private async Task OnCreateResources(CanvasControl canvasControl, CancellationToken cancellationToken = default)
    {
        if (canvasControl is null || Wallpaper is null)
        {
            return;
        }

        try
        {
            IsInitialized = false;
            logger.LogInformation($"开始加载壁纸预览: {Wallpaper.Title}");

            var bitmap = await LoadImageAsync(Wallpaper.Url, canvasControl, cancellationToken);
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
            logger.LogError(ex, $"加载壁纸预览失败: {ex.Message}");
        }
    }

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private async Task OnDownloadWallpaper(ResolutionInfoDto resolution, CancellationToken cancellation = default)
    {
        if (Wallpaper == null)
        {
            return;
        }

        try
        {
            IsDownloading = true;
            logger.LogInformation($"开始后台下载壁纸: {Wallpaper.Title}");

            var downloadId = await downloadService.DownloadAsync(Wallpaper, resolution, cancellation);
            logger.LogInformation($"后台下载壁纸的任务ID: {downloadId}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"开始后台下载壁纸失败: {ex.Message}");
        }
        finally
        {
            IsDownloading = false;
        }
    }

    [RelayCommand]
    private void OnResetEffects()
    {
        Exposure = Blur = Tint = Temperature = Contrast = 0;
        Saturation = PixelScale = 1;
        CornerRadius = 0;
    }

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false, FlowExceptionsToTaskScheduler = true)]
    private async Task OnExportWallpaper(CancellationToken cancellationToken = default)
    {
        if (Wallpaper == null || WallpaperImage == null)
        {
            return;
        }

        try
        {
            IsExporting = true;
            var success = await exportService.ExportWallpaperAsync(
                 WallpaperImage,
                 (contrast: Contrast,
                  exposure: Exposure,
                  tint: Tint,
                  temperature: Temperature,
                  saturation: Saturation,
                  blur: Blur,
                  pixelScale: PixelScale),
                 CornerRadius);
            if (success)
            {
                //发送通知
            }
        }
        catch (Exception ex)
        {
            //发送通知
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

    #region Private Methods
    private async Task<CanvasBitmap?> LoadImageAsync(string uri, CanvasControl canvasControl, CancellationToken cancellationToken)
    {
        try
        {
            var cachedPath = await imageCacheService.GetFileFromCacheAsync(uri, cancellationToken);
            if (cancellationToken.IsCancellationRequested || string.IsNullOrEmpty(cachedPath))
            {
                return null;
            }

            return await CanvasBitmap.LoadAsync(canvasControl, cachedPath);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "加载图片失败: {Message}", ex.Message);
            return null;
        }
    }
    #endregion
}
