// Copyright (c) hippieZhou. All rights reserved.

using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.Views.Controls;

public sealed partial class HeroBanner : UserControl
{
    public HeroBanner()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty]
    public partial string? Source { get; set; }

    [GeneratedDependencyProperty]
    public partial string? Title { get; set; }

    [GeneratedDependencyProperty]
    public partial string? Subtitle { get; set; }
}
