// Copyright (c) hippieZhou. All rights reserved.

using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class HeroBanner : UserControl
{
    public HeroBanner()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty]
    public partial object? Source { get; set; }

    [GeneratedDependencyProperty]
    public partial string? Title { get; set; }

    [GeneratedDependencyProperty]
    public partial string? Subtitle { get; set; }
}
