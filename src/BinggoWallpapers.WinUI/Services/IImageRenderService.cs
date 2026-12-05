// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace BinggoWallpapers.WinUI.Services;

public interface IImageRenderService
{
    void DrawUserImageOnScreen(
        CanvasDrawingSession session,
        CanvasBitmap userImage,
        Rect screenRect,
        Rect imageDrawRect,
        (float contrast, float exposure, float tint, float temperature, float saturation, float blur, float pixelScale) effect,
        float cornerRadius = 0);
}
