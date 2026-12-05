// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.Helpers;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace BinggoWallpapers.WinUI.Services.Impl;

public class ImageRenderService : IImageRenderService
{
    public void DrawUserImageOnScreen(
        CanvasDrawingSession session,
        CanvasBitmap userImage,
        Rect screenRect,
        Rect imageDrawRect,
        (float contrast, float exposure, float tint, float temperature, float saturation, float blur, float pixelScale) effect,
        float cornerRadius = 0)
    {
        ImageDrawingHelper.DrawImageWithEffects(session, userImage, effect, screenRect, imageDrawRect, cornerRadius);
    }
}
