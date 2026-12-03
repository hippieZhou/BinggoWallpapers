// Copyright (c) hippieZhou. All rights reserved.

using System.Windows.Input;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class GalleryFooter : UserControl
{
    public GalleryFooter()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty]
    public partial bool IsEmpty { get; set; }

    [GeneratedDependencyProperty]
    public partial bool IsLoading { get; set; }

    [GeneratedDependencyProperty]
    public partial ICommand? RefreshCommand { get; set; }

    public static string ResolveState(bool isLoading, bool isEmpty)
    {
        if (isLoading)
        {
            return "Loading";
        }

        return isEmpty ? "Empty" : "Idle";
    }
}
