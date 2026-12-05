// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.DTOs;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class WallpaperMetadataCard : UserControl
{
    public WallpaperMetadataCard()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty]
    public partial WallpaperInfoDto? Model { get; set; }

    [GeneratedDependencyProperty]
    public partial TransitionHelper? Helper { get; set; }
}
