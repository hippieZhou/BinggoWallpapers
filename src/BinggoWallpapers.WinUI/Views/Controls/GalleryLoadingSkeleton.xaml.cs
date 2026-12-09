// Copyright (c) hippieZhou. All rights reserved.

using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class GalleryLoadingSkeleton : UserControl
{
    public GalleryLoadingSkeleton()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty(DefaultValue = false)]
    public partial bool IsLoading { get; set; }
}
