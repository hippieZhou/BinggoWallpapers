// Copyright (c) hippieZhou. All rights reserved.

using System.Windows.Input;
using BinggoWallpapers.WinUI.Services;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class WallpaperCanvas : UserControl
{
    private readonly IImageRenderService _renderService;
    private readonly ILogger<WallpaperCanvas> _logger;
    private bool _isUnloaded;

    public WallpaperCanvas()
    {
        InitializeComponent();
        _renderService = App.GetService<IImageRenderService>();
        _logger = App.GetService<ILogger<WallpaperCanvas>>();
        Unloaded += OnUnloaded;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isUnloaded = true;
        Unloaded -= OnUnloaded;

        if (Canvas is not null)
        {
            Canvas.CreateResources -= Canvas_CreateResources;
            Canvas.Draw -= Canvas_Draw;
            Canvas.RemoveFromVisualTree();
        }
    }

    private void InvalidateCanvas()
    {
        if (!_isUnloaded && Canvas is not null)
        {
            Canvas.Invalidate();
        }
    }

    #region DependencyProperties

    [GeneratedDependencyProperty]
    public partial ICommand? CreateResourcesCommand { get; set; }

    [GeneratedDependencyProperty]
    public partial CanvasBitmap? WallpaperImage { get; set; }

    [GeneratedDependencyProperty]
    public partial float ExposureAmount { get; set; }

    [GeneratedDependencyProperty]
    public partial float TemperatureAmount { get; set; }

    [GeneratedDependencyProperty]
    public partial float TintAmount { get; set; }

    [GeneratedDependencyProperty]
    public partial float ContrastAmount { get; set; }

    [GeneratedDependencyProperty]
    public partial float SaturationAmount { get; set; }

    [GeneratedDependencyProperty]
    public partial float BlurAmount { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 1F)]
    public partial float Pixelation { get; set; }

    [GeneratedDependencyProperty]
    public partial bool IsInitialized { get; set; }

    [GeneratedDependencyProperty]
    public new partial double CornerRadius { get; set; }

    #endregion

    #region OnPropertyChanged

    partial void OnIsInitializedPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        if (_isUnloaded)
        {
            return;
        }

        PR.Visibility = e.NewValue is true ? Visibility.Collapsed : Visibility.Visible;
        InvalidateCanvas();
    }

    partial void OnExposureAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnTemperatureAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnTintAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnContrastAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnSaturationAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnBlurAmountPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnPixelationPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    partial void OnCornerRadiusPropertyChanged(DependencyPropertyChangedEventArgs e) => InvalidateCanvas();

    #endregion

    private void Canvas_CreateResources(CanvasControl sender, CanvasCreateResourcesEventArgs args)
    {
        if (_isUnloaded)
        {
            return;
        }

        CreateResourcesCommand?.Execute(sender);
        InvalidateCanvas();
    }

    private void Canvas_Draw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        if (_isUnloaded || IsInitialized is false || WallpaperImage is null)
        {
            return;
        }

        var session = args.DrawingSession;
        var canvasSize = sender.Size;
        if (canvasSize.Width <= 0 || canvasSize.Height <= 0 ||
            WallpaperImage.Size.Width <= 0 || WallpaperImage.Size.Height <= 0)
        {
            return;
        }

        try
        {
            // 计算壁纸图片在画布中的显示区域（保持宽高比，居中显示）
            var imageAspectRatio = WallpaperImage.Size.Width / WallpaperImage.Size.Height;
            var canvasAspectRatio = canvasSize.Width / canvasSize.Height;

            Rect imageRect;
            if (imageAspectRatio > canvasAspectRatio)
            {
                // 图片更宽，按宽度填充
                var drawWidth = canvasSize.Width;
                var drawHeight = drawWidth / imageAspectRatio;
                var offsetY = (canvasSize.Height - drawHeight) / 2;
                imageRect = new Rect(0, offsetY, drawWidth, drawHeight);
            }
            else
            {
                // 图片更高，按高度填充
                var drawHeight = canvasSize.Height;
                var drawWidth = drawHeight * imageAspectRatio;
                var offsetX = (canvasSize.Width - drawWidth) / 2;
                imageRect = new Rect(offsetX, 0, drawWidth, drawHeight);
            }

            // 准备效果参数
            var effect = (
                contrast: ContrastAmount,
                exposure: ExposureAmount,
                tint: TintAmount,
                temperature: TemperatureAmount,
                saturation: SaturationAmount,
                blur: BlurAmount,
                pixelScale: Pixelation);

            // 应用效果并绘制壁纸（使用统一的圆角半径）
            _renderService.DrawUserImageOnScreen(session, WallpaperImage, imageRect, imageRect, effect, (float)CornerRadius);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"绘制壁纸画布时发生错误:{ex.Message}");
        }
    }
}
