// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Models.Dtos;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.Views.Controls;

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
