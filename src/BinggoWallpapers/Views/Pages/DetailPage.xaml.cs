// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace BinggoWallpapers.Views.Pages;

public sealed partial class DetailPage : Page
{
    public DetailViewModel ViewModel { get; }

    public DetailPage()
    {
        ViewModel = App.GetService<DetailViewModel>();
        InitializeComponent();
        Loaded += OnPageLoaded;
    }

    protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
    {
        base.OnNavigatingFrom(e);

        if (e.NavigationMode == NavigationMode.Back)
        {
            var animationService = ConnectedAnimationService.GetForCurrentView();
            animationService.DefaultDuration = HomePage.WallpaperConnectedAnimationDuration;
            var animation = animationService.PrepareToAnimate(HomePage.WallpaperConnectedAnimationKey, WallpaperCanvas);
            animation.Configuration = new DirectConnectedAnimationConfiguration();
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        Bindings.StopTracking();
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnPageLoaded;

        var animation = ConnectedAnimationService.GetForCurrentView()
            .GetAnimation(HomePage.WallpaperConnectedAnimationKey);
        if (animation is not null && !animation.TryStart(WallpaperCanvas, new UIElement[] { FloatingToolbar }))
        {
            animation.Cancel();
        }
    }

    private void OnFloatingToolbarLoaded(object sender, RoutedEventArgs e)
    {
        if (!ToolbarShadow.Receivers.Contains(ShadowCastGrid))
        {
            ToolbarShadow.Receivers.Add(ShadowCastGrid);
        }
    }
}
