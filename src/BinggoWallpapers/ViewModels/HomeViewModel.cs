// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Models;
using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Models.Messages;
using BinggoWallpapers.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.WinUI.Collections;
using Microsoft.Extensions.Logging;
using Microsoft.Windows.BadgeNotifications;

namespace BinggoWallpapers.ViewModels;

public partial class HomeViewModel : ObservableRecipient, IRecipient<RefreshWallpapersCompletedMessage>
{
    private readonly IMarketSelectorService _marketSelectorService;
    private readonly IManagementService _managementService;
    private readonly INavigationService _navigationService;
    private readonly IUIDispatcher _uiDispatcher;
    private readonly ILogger<HomeViewModel> _logger;
    private readonly Dictionary<MarketInfoDto, IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto>> _collectionCache = [];
    private CancellationTokenSource? _loadCts;
    private MarketInfoDto _loadedMarket;

    [ObservableProperty]
    public partial IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto> Wallpapers { get; set; }

    [ObservableProperty]
    public partial WallpaperInfoDto Today { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsContentVisible))]
    public partial bool IsInitialLoading { get; set; } = true;

    public bool IsContentVisible => !IsInitialLoading;

    [ObservableProperty]
    public partial bool IsEmpty { get; set; } = true;

    [ObservableProperty]
    public partial WallpaperInfoDto SelectedWallpaper { get; set; }

    public double SavedScrollOffset { get; set; }

    public HomeViewModel(
        IMarketSelectorService marketSelectorService,
        IManagementService managementService,
        INavigationService navigationService,
        IUIDispatcher uiDispatcher,
        IMessenger messenger,
        ILogger<HomeViewModel> logger) : base(messenger)
    {
        _marketSelectorService = marketSelectorService;
        _managementService = managementService;
        _navigationService = navigationService;
        _uiDispatcher = uiDispatcher;
        _logger = logger;

        IsActive = true;
    }

    partial void OnWallpapersChanged(IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto> value)
    {
        IsEmpty = value is not { Count: > 0 };
    }

    [RelayCommand]
    private Task OnLoaded() => LoadCurrentMarketAsync();

    private async Task LoadCurrentMarketAsync(CancellationToken externalToken = default)
    {
        var market = _marketSelectorService.Market;
        if (market is null)
        {
            return;
        }

        if (_loadedMarket == market && Today is not null && Wallpapers is not null)
        {
            IsInitialLoading = false;
            return;
        }

        _loadCts?.Cancel();
        _loadCts?.Dispose();
        var cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
        _loadCts = cts;
        var token = cts.Token;

        IsInitialLoading = true;
        try
        {
            var today = await _managementService.GetLatestAsync(market, token);
            token.ThrowIfCancellationRequested();

            if (!_collectionCache.TryGetValue(market, out var collection))
            {
                collection = new IncrementalLoadingCollection<WallpaperInfoSource, WallpaperInfoDto>(
                    source: new WallpaperInfoSource(market, _managementService),
                    itemsPerPage: 20,
                    onStartLoading: () => _ = _uiDispatcher.EnqueueAsync(() => IsLoading = true),
                    onEndLoading: () => _ = _uiDispatcher.EnqueueAsync(() =>
                    {
                        IsLoading = false;
                        IsEmpty = Wallpapers is not { Count: > 0 };
                    }),
                    onError: ex =>
                    {
                        _logger.LogError(ex, "加载壁纸失败");
                        _ = _uiDispatcher.EnqueueAsync(() =>
                        {
                            IsLoading = false;
                            IsEmpty = Wallpapers is not { Count: > 0 };
                        });
                    });
                _collectionCache[market] = collection;
            }

            Today = today;
            Wallpapers = collection;

            if (Wallpapers is { Count: 0, HasMoreItems: true })
            {
                await Wallpapers.LoadMoreItemsAsync(20);
            }

            if (!token.IsCancellationRequested)
            {
                IsEmpty = Wallpapers is not { Count: > 0 };
                _loadedMarket = market;
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer load or refresh request
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载首页壁纸失败");
            IsEmpty = Wallpapers is not { Count: > 0 };
        }
        finally
        {
            if (ReferenceEquals(_loadCts, cts))
            {
                IsInitialLoading = false;
            }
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
            IsEmpty = Wallpapers is not { Count: > 0 };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载更多壁纸失败");
        }
    }

    [RelayCommand]
    private void OnWallpaperSelected(WallpaperInfoDto wallpaper)
    {
        SelectedWallpaper = wallpaper;
        _navigationService.NavigateTo<DetailViewModel>(wallpaper);
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task Refresh(CancellationToken cancellationToken)
    {
        IsLoading = true;
        try
        {
            if (RuntimeHelper.IsMSIX)
            {
                BadgeNotificationManager.Current.SetBadgeAsGlyph(BadgeNotificationGlyph.Activity);
            }

            await _managementService.RunCollectionAsync(cancellationToken);
            _collectionCache.Clear();
            _loadedMarket = null;
            await LoadCurrentMarketAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "刷新壁纸失败");
        }
        finally
        {
            if (RuntimeHelper.IsMSIX)
            {
                BadgeNotificationManager.Current.ClearBadge();
            }

            IsLoading = false;
        }
    }

    public void Receive(RefreshWallpapersCompletedMessage message)
    {
        _loadedMarket = null;
        _ = LoadCurrentMarketAsync();
    }
}
