// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Windows.System;
using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.Models;

namespace BinggoWallpapers.ViewModels;

/// <summary>
/// 下载列表管理 ViewModel（Singleton，贯穿应用生命周期监听下载进度与状态）
/// </summary>
public sealed partial class DownloadsViewModel : ObservableObject, IDisposable
{
    private readonly IDownloadService _downloadService;
    private readonly IDownloadSelectorService _downloadSelectorService;
    private readonly IUIDispatcher _dispatcher;
    private readonly ILogger<DownloadsViewModel> _logger;
    private readonly Dictionary<Guid, DownloadItemViewModel> _itemsById = [];

    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = [];

    [ObservableProperty]
    public partial bool HasActiveDownloads { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyCanExecuteChangedFor(nameof(ClearHistoryCommand))]
    public partial bool HasDownloads { get; set; }

    public bool IsEmpty => !HasDownloads;

    public DownloadsViewModel(
        IDownloadService downloadService,
        IDownloadSelectorService downloadSelectorService,
        IUIDispatcher dispatcher,
        ILogger<DownloadsViewModel> logger)
    {
        _downloadService = downloadService;
        _downloadSelectorService = downloadSelectorService;
        _dispatcher = dispatcher;
        _logger = logger;

        _downloadService.DownloadProgressUpdated += OnDownloadProgressUpdated;
        _downloadService.DownloadStatusChanged += OnDownloadStatusChanged;

        SyncExistingDownloads();
    }

    private void SyncExistingDownloads()
    {
        foreach (var download in _downloadService.GetAllDownloads())
        {
            if (_itemsById.ContainsKey(download.DownloadId))
            {
                continue;
            }

            var item = CreateItem(download);
            Downloads.Add(item);
            _itemsById[download.DownloadId] = item;
        }

        UpdateSummaryState();
    }

    private void OnDownloadProgressUpdated(object? sender, DownloadProgressEventArgs e)
    {
        _ = _dispatcher.EnqueueAsync(() => UpdateOrInsertItem(e.DownloadInfo));
    }

    private void OnDownloadStatusChanged(object? sender, DownloadStatusEventArgs e)
    {
        _ = _dispatcher.EnqueueAsync(() => UpdateOrInsertItem(e.DownloadInfo));
    }

    private void UpdateOrInsertItem(DownloadInfoDto downloadInfo)
    {
        // Ignore stale events for items already removed/cleared from the queue
        if (_downloadService.GetDownloadById(downloadInfo.DownloadId) is null)
        {
            return;
        }

        if (_itemsById.TryGetValue(downloadInfo.DownloadId, out var existing))
        {
            existing.UpdateFromDto();
        }
        else
        {
            var item = CreateItem(downloadInfo);
            // 最新下载任务置顶（参照 Edge 浏览器下载列表）
            Downloads.Insert(0, item);
            _itemsById[downloadInfo.DownloadId] = item;
        }

        UpdateSummaryState();
    }

    private DownloadItemViewModel CreateItem(DownloadInfoDto downloadInfo)
    {
        return new DownloadItemViewModel(downloadInfo, _downloadService, RemoveItemAsync, _logger);
    }

    private async Task RemoveItemAsync(Guid downloadId)
    {
        await _downloadService.DeleteDownloadAsync(downloadId);

        if (_itemsById.Remove(downloadId, out var item))
        {
            Downloads.Remove(item);
            UpdateSummaryState();
        }
    }

    private void UpdateSummaryState()
    {
        HasDownloads = Downloads.Count > 0;
        HasActiveDownloads = Downloads.Any(item => item.IsActive);
    }

    public void Dispose()
    {
        _downloadService.DownloadProgressUpdated -= OnDownloadProgressUpdated;
        _downloadService.DownloadStatusChanged -= OnDownloadStatusChanged;
    }

    [RelayCommand(CanExecute = nameof(HasDownloads))]
    private async Task ClearHistoryAsync()
    {
        try
        {
            await _downloadService.ClearDownloadQueueAsync();
            Downloads.Clear();
            _itemsById.Clear();
            UpdateSummaryState();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清空下载记录失败");
        }
    }

    [RelayCommand]
    private async Task OpenDownloadFolderAsync()
    {
        try
        {
            var path = string.IsNullOrWhiteSpace(_downloadSelectorService.DownloadPath)
                ? AppInfo.DefaultPicturesPath
                : _downloadSelectorService.DownloadPath;

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            await Launcher.LaunchFolderPathAsync(path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开下载目录失败");
        }
    }
}
