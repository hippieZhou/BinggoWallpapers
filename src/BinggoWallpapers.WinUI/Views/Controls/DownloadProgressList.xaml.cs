// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class DownloadProgressList : UserControl
{
    public DownloadsViewModel ViewModel { get; }

    public DownloadProgressList()
    {
        ViewModel = App.GetService<DownloadsViewModel>();
        InitializeComponent();
    }
}
