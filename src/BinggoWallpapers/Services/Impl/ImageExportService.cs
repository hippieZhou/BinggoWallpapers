// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using WinRT.Interop;
using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.Infrastructure.Helpers;

namespace BinggoWallpapers.Services.Impl;

public class ImageExportService(ILogger<ImageExportService> logger) : IImageExportService
{
    public async Task<bool> ExportWallpaperAsync(
        CanvasBitmap wallpaperImage,
        (float contrast, float exposure, float tint, float temperature, float saturation, float blur, float pixelScale) effect,
        float cornerRadius = 0,
        float scaleFactor = 2.0f,
        CancellationToken cancellationToken = default)
    {
        if (wallpaperImage == null)
        {
            logger.LogWarning("壁纸图片为空，无法导出");
            return false;
        }

        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                DefaultFileExtension = ".png",
                SuggestedFileName = $"{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            picker.FileTypeChoices.Add("PNG图片", new[] { ".png" });
            picker.FileTypeChoices.Add("JPEG图片", new[] { ".jpg", ".jpeg" });

            // 获取窗口句柄
            var hwnd = App.MainWindow.GetWindowHandle();
            InitializeWithWindow.Initialize(picker, hwnd);

            var file = await picker.PickSaveFileAsync().AsTask(cancellationToken);
            if (file == null)
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            return await ExportWallpaperToFileAsync(wallpaperImage, file, effect, cornerRadius, scaleFactor, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "导出壁纸失败");
            return false;
        }
    }

    private async Task<bool> ExportWallpaperToFileAsync(
        CanvasBitmap wallpaperImage,
        StorageFile file,
        (float contrast, float exposure, float tint, float temperature, float saturation, float blur, float pixelScale) effect,
        float cornerRadius,
        float scaleFactor,
        CancellationToken cancellationToken)
    {
        try
        {
            var imageSize = wallpaperImage.Size;
            var highResWidth = (float)(imageSize.Width * scaleFactor);
            var highResHeight = (float)(imageSize.Height * scaleFactor);

            // 创建离屏渲染目标（使用原始 DPI，避免与 scaled 尺寸叠加导致 scaleFactor² 倍显存分配）
            using var renderTarget = new CanvasRenderTarget(
                wallpaperImage.Device,
                highResWidth,
                highResHeight,
                wallpaperImage.Dpi);

            using (var session = renderTarget.CreateDrawingSession())
            {
                session.Clear(Windows.UI.Color.FromArgb(0, 0, 0, 0));

                // Transform 已按 scaleFactor 缩放，圆角半径无需重复乘以 scaleFactor
                session.Transform = System.Numerics.Matrix3x2.CreateScale(scaleFactor);

                var imageRect = new Rect(0, 0, wallpaperImage.Size.Width, wallpaperImage.Size.Height);
                ImageDrawingHelper.DrawImageWithEffects(session, wallpaperImage, effect, imageRect, imageRect, cornerRadius);
            }

            // 覆盖保存前截断流，避免旧文件尾部残留脏字节
            using var stream = await file.OpenAsync(FileAccessMode.ReadWrite).AsTask(cancellationToken);
            stream.Size = 0;
            await SaveRenderTargetToStreamAsync(renderTarget, stream, file.FileType, cancellationToken);

            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "导出壁纸到文件失败");
            return false;
        }
    }

    private static async Task SaveRenderTargetToStreamAsync(
        CanvasRenderTarget renderTarget,
        IRandomAccessStream stream,
        string fileType,
        CancellationToken cancellationToken)
    {
        var format = fileType.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => BitmapEncoder.JpegEncoderId,
            ".png" => BitmapEncoder.PngEncoderId,
            _ => BitmapEncoder.PngEncoderId
        };

        // 获取像素数据
        var pixelBytes = renderTarget.GetPixelBytes();

        // 创建编码器
        var encoder = await BitmapEncoder.CreateAsync(format, stream).AsTask(cancellationToken);

        // 设置像素数据
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            renderTarget.SizeInPixels.Width,
            renderTarget.SizeInPixels.Height,
            renderTarget.Dpi,
            renderTarget.Dpi,
            pixelBytes);

        // 如果是JPEG，设置插值模式以提高质量
        if (format == BitmapEncoder.JpegEncoderId)
        {
            encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;
            // 注意：JPEG质量设置在某些WinUI版本中可能不可用，使用默认质量
        }

        await encoder.FlushAsync().AsTask(cancellationToken);
    }
}
