using BinggoWallpapers.Models.Dtos;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.Views.Controls;

public sealed partial class WallpaperCard : UserControl
{
    public WallpaperCard()
    {
        InitializeComponent();
    }

    [GeneratedDependencyProperty]
    public partial WallpaperInfoDto? Model { get; set; }
}
