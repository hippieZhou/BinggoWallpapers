// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Models;
using BinggoWallpapers.ViewModels;

namespace BinggoWallpapers;

public sealed partial class ShellWindow : WindowEx
{
    public ShellViewModel ViewModel { get; } = App.GetService<ShellViewModel>();

    public ShellWindow()
    {
        InitializeComponent();
        this.CenterOnScreen();
        this.SetAppTitleBar(AppTitleBar, "Assets/WindowIcon.ico", AppInfo.AppTitle);
        ViewModel.Initialize(NavFrame);
    }
}
