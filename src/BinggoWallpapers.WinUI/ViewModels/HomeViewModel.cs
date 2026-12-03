// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Services;
using BinggoWallpapers.WinUI.Messages;
using BinggoWallpapers.WinUI.Models;
using BinggoWallpapers.WinUI.Selectors;
using BinggoWallpapers.WinUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.WinUI.Collections;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Windows.BadgeNotifications;

namespace BinggoWallpapers.WinUI.ViewModels;

public partial class HomeViewModel : ObservableRecipient, INavigationAware, IRecipient<RefreshWallpapersCompletedMessage>
{
    private readonly IMarketSelectorService _marketSelectorService;
    private readonly IManagementService _managementService;
    private readonly INavigationService _navigationService;
    private readonly IUIDispatcher _uiDispatcher;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<HomeViewModel> _logger;
    private MarketInfoDto _loadedMarket;

    [ObservableProperty]
    public partial IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto> Wallpapers { get; set; }

    [ObservableProperty]
    public partial WallpaperInfoDto Today { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial WallpaperInfoDto SelectedWallpaper { get; set; }

    public double SavedScrollOffset { get; set; }

    public HomeViewModel(
        IMarketSelectorService marketSelectorService,
        IManagementService managementService,
        INavigationService navigationService,
        IUIDispatcher uiDispatcher,
        IMemoryCache memoryCache,
        IMessenger messenger,
        ILogger<HomeViewModel> logger) : base(messenger)
    {
        _marketSelectorService = marketSelectorService;
        _managementService = managementService;
        _navigationService = navigationService;
        _uiDispatcher = uiDispatcher;
        _memoryCache = memoryCache;
        _logger = logger;

        IsActive = true;
    }

    public void OnNavigatedFrom()
    {
    }

    public void OnNavigatedTo(object parameter)
    {
    }

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private async Task OnLoaded(CancellationToken cancellationToken = default)
    {
        var market = _marketSelectorService.Market;
        if (market is null)
        {
            return;
        }

        // Skip redundant reload when returning to the cached HomePage with the same market
        if (_loadedMarket == market && Today is not null && Wallpapers is not null)
        {
            return;
        }

        _loadedMarket = market;
        Today = await _managementService.GetLatestAsync(market, cancellationToken);
        Wallpapers = _memoryCache.GetOrCreate(market, entry =>
        {
            return new IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto>(
                source: new WallpaperInfoSource(_marketSelectorService, _managementService),
                itemsPerPage: 20,
                onStartLoading: () => _ = _uiDispatcher.EnqueueAsync(() => IsLoading = true),
                onEndLoading: () => _ = _uiDispatcher.EnqueueAsync(() => IsLoading = false),
                onError: ex =>
                {
                    _logger.LogError(ex, $"加载壁纸失败: {ex.Message}");
                    _ = _uiDispatcher.EnqueueAsync(() => IsLoading = false);
                });
        });

        // ItemsView 不会自动触发 ISupportIncrementalLoading，首次加载时主动拉取第一页
        if (Wallpapers is { Count: 0, HasMoreItems: true })
        {
            await Wallpapers.LoadMoreItemsAsync(20);
        }
    }

    public async Task LoadMoreAsync()
    {
        if (IsLoading || Wallpapers is not { HasMoreItems: true })
        {
            return;
        }

        try
        {
            await Wallpapers.LoadMoreItemsAsync(20);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载更多壁纸失败: {Message}", ex.Message);
        }
    }

    [RelayCommand]
    private void OnWallpaperSelected(WallpaperInfoDto wallpaper)
    {
        SelectedWallpaper = wallpaper;

        // 导航到详情页
        _navigationService.NavigateTo<DetailViewModel>(wallpaper);
    }

    [RelayCommand(FlowExceptionsToTaskScheduler = true, AllowConcurrentExecutions = false)]
    private async Task Refresh(CancellationToken cancellationToken)
    {
        IsLoading = true;
        try
        {
            BadgeNotificationManager.Current.SetBadgeAsGlyph(BadgeNotificationGlyph.Activity);

            await Task.Run(async () =>
            {
                await _managementService.RunCollectionAsync(cancellationToken);
                if (_memoryCache is MemoryCache memoryCache)
                {
                    memoryCache.Clear();
                }
            }, cancellationToken);

            _loadedMarket = null;
            await OnLoaded(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, ex.Message);
        }
        finally
        {
            BadgeNotificationManager.Current.ClearBadge();
            IsLoading = false;
        }
    }

    public void Receive(RefreshWallpapersCompletedMessage message)
    {
        _loadedMarket = null;
        LoadedCommand.Execute(CancellationToken.None);
    }
}
