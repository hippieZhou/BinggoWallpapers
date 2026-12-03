// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.WinUI.Models;
using BinggoWallpapers.WinUI.ViewModels;
using CommunityToolkit.WinUI;
using CommunityToolkit.WinUI.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace BinggoWallpapers.WinUI.Views.Pages;

public sealed partial class HomePage : Page
{
    public const string WallpaperConnectedAnimationKey = "WallpaperConnectedAnimation";
    public static readonly TimeSpan WallpaperConnectedAnimationDuration = TimeSpan.FromMilliseconds(600);
    private bool _shouldRestoreScrollPosition;

    public HomeViewModel ViewModel { get; }

    public HomePage()
    {
        ViewModel = App.GetService<HomeViewModel>();
        InitializeComponent();
        Loaded += OnPageLoaded;
    }

    public static bool IsEmpty(IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto>? items)
    {
        return items is null || !items.Any();
    }

    public static string FormatDateTime(DateTime? dateTime)
    {
        return dateTime?.ToString("yyyy-MM-dd") ?? string.Empty;
    }

    protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
    {
        base.OnNavigatingFrom(e);

        if (e.NavigationMode == NavigationMode.New && e.SourcePageType == typeof(DetailPage))
        {
            var sourceElement = FindConnectedAnimationElement(ViewModel.SelectedWallpaper);
            if (sourceElement is not null)
            {
                var animationService = ConnectedAnimationService.GetForCurrentView();
                animationService.DefaultDuration = WallpaperConnectedAnimationDuration;
                var animation = animationService.PrepareToAnimate(WallpaperConnectedAnimationKey, sourceElement);
                animation.Configuration = new GravityConnectedAnimationConfiguration();
            }
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.SavedScrollOffset = PageScrollViewer.VerticalOffset;
        Bindings.StopTracking();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _shouldRestoreScrollPosition = e.NavigationMode == NavigationMode.Back;
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (!_shouldRestoreScrollPosition)
        {
            return;
        }

        _shouldRestoreScrollPosition = false;
        DispatcherQueue.TryEnqueue(() =>
        {
            try
            {
                if (ViewModel.SavedScrollOffset > 0)
                {
                    PageScrollViewer.ChangeView(null, ViewModel.SavedScrollOffset, null, disableAnimation: true);
                    PageScrollViewer.UpdateLayout();
                    GalleryView.UpdateLayout();
                }

                // Wait one tick after scroll restoration so ItemsRepeater realizes the target container
                DispatcherQueue.TryEnqueue(TryStartBackConnectedAnimation);
            }
            catch
            {
                // Ignore transient layout state when restoring scroll position or animation
            }
        });
    }

    private void TryStartBackConnectedAnimation()
    {
        var animation = ConnectedAnimationService.GetForCurrentView().GetAnimation(WallpaperConnectedAnimationKey);
        if (animation is null)
        {
            return;
        }

        var targetElement = FindConnectedAnimationElement(ViewModel.SelectedWallpaper);
        if (targetElement is not null)
        {
            animation.Configuration = new DirectConnectedAnimationConfiguration();
            if (!animation.TryStart(targetElement))
            {
                animation.Cancel();
            }
        }
        else
        {
            animation.Cancel();
        }
    }

    private UIElement? FindConnectedAnimationElement(WallpaperInfoDto? wallpaper)
    {
        if (wallpaper is null)
        {
            return null;
        }

        if (GalleryView.TryGetElementForItem(wallpaper) is { } container)
        {
            return container.FindDescendant("WallpaperImage") as UIElement ?? container;
        }

        return ReferenceEquals(wallpaper, ViewModel.Today) ? HeroHeader : null;
    }

    private async void OnPageScrollViewerViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
    {
        if (PageScrollViewer.ScrollableHeight <= 0)
        {
            return;
        }

        var remainingDistance = PageScrollViewer.ScrollableHeight - PageScrollViewer.VerticalOffset;
        if (remainingDistance <= PageScrollViewer.ViewportHeight)
        {
            await ViewModel.LoadMoreAsync();
        }
    }

    private void OnHeroHeaderTapped(object sender, TappedRoutedEventArgs e)
    {
        if (ViewModel.Today is not null)
        {
            ViewModel.WallpaperSelectedCommand.Execute(ViewModel.Today);
        }
    }
}
