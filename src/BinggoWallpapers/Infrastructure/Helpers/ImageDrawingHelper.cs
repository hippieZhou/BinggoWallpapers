// Copyright (c) hippieZhou. All rights reserved.

using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.Foundation;

namespace BinggoWallpapers.Infrastructure.Helpers;

/// <summary>
/// 图片绘制辅助类，提供图片效果应用和圆角裁剪的公共方法
/// </summary>
public static class ImageDrawingHelper
{
    public static void DrawImageWithEffects(
        CanvasDrawingSession session,
        CanvasBitmap sourceImage,
        (float contrast, float exposure, float tint, float temperature, float saturation, float blur, float pixelScale) effect,
        Rect targetRect,
        Rect imageDrawRect,
        float cornerRadius = 0)
    {
        var pixelScale = Math.Max(0.1f, effect.pixelScale);

        using var scaleUp = new ScaleEffect
        {
            Source = sourceImage,
            Scale = new Vector2(pixelScale, pixelScale),
            InterpolationMode = CanvasImageInterpolation.NearestNeighbor,
            BorderMode = EffectBorderMode.Hard
        };
        using var scaleDown = new ScaleEffect
        {
            Source = scaleUp,
            Scale = new Vector2(1f / pixelScale, 1f / pixelScale),
            InterpolationMode = CanvasImageInterpolation.NearestNeighbor,
            BorderMode = EffectBorderMode.Hard
        };
        using var blur = new GaussianBlurEffect
        {
            Source = scaleDown,
            BlurAmount = Math.Max(0f, effect.blur),
            BorderMode = EffectBorderMode.Hard
        };
        using var saturation = new SaturationEffect
        {
            Source = blur,
            Saturation = effect.saturation
        };
        using var temperatureAndTint = new TemperatureAndTintEffect
        {
            Source = saturation,
            Temperature = effect.temperature,
            Tint = effect.tint
        };
        using var exposure = new ExposureEffect
        {
            Source = temperatureAndTint,
            Exposure = effect.exposure
        };
        using var contrast = new ContrastEffect
        {
            Source = exposure,
            Contrast = effect.contrast
        };

        var sourceRect = new Rect(0, 0, sourceImage.SizeInPixels.Width, sourceImage.SizeInPixels.Height);

        if (cornerRadius > 0)
        {
            var width = (float)targetRect.Width;
            var height = (float)targetRect.Height;
            var radius = Math.Min(cornerRadius, Math.Min(width, height) / 2);

            using var roundedRect = CanvasGeometry.CreateRoundedRectangle(
                session.Device,
                (float)targetRect.X,
                (float)targetRect.Y,
                width,
                height,
                radius,
                radius);

            using (session.CreateLayer(1.0f, roundedRect))
            {
                session.DrawImage(contrast, imageDrawRect, sourceRect);
            }
        }
        else
        {
            using (session.CreateLayer(1.0f, targetRect))
            {
                session.DrawImage(contrast, imageDrawRect, sourceRect);
            }
        }
    }
}
