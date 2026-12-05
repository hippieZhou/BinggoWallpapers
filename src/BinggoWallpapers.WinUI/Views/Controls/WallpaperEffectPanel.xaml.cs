// Copyright (c) hippieZhou. All rights reserved.

using System.Globalization;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class WallpaperEffectPanel : UserControl
{
    public CultureInfo Culture { get; } = CultureInfo.CurrentCulture;

    public WallpaperEffectPanel()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public partial float Exposure { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public partial float Temperature { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public partial float Tint { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public partial float Contrast { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 1F)]
    public partial float Saturation { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public partial float Blur { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 1F)]
    public partial float PixelScale { get; set; }

    [GeneratedDependencyProperty(DefaultValue = 0F)]
    public new partial float CornerRadius { get; set; }
}
