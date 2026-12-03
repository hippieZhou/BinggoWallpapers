// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Services;
using BinggoWallpapers.WinUI.Messages;
using BinggoWallpapers.WinUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;

namespace BinggoWallpapers.WinUI.ViewModels;

public sealed partial class ArchiveSyncViewModel : ObservableRecipient
{
    private readonly IGitHubStorageService _gitHubStorageService;
    private readonly IUIDispatcher _dispatcher;
    private readonly ILogger<ArchiveSyncViewModel> _logger;
    private readonly DispatcherTimer _timer;

    public ArchiveSyncViewModel(
        IGitHubStorageService gitHubStorageService,
        IUIDispatcher dispatcher,
        IMessenger messenger,
        ILogger<ArchiveSyncViewModel> logger) : base(messenger)
    {
        _gitHubStorageService = gitHubStorageService;
        _dispatcher = dispatcher;
        _logger = logger;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => ElapsedSeconds++;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CloseButtonText))]
    public partial bool IsSyncing { get; set; }

    [ObservableProperty]
    public partial bool IsIndeterminate { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PercentageText))]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial int CompletedFiles { get; set; }

    [ObservableProperty]
    public partial int TotalFiles { get; set; }

    [ObservableProperty]
    public partial int SavedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElapsedText))]
    public partial int ElapsedSeconds { get; set; }

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = "Preparing archive sync...";

    public string PercentageText => IsIndeterminate ? "..." : $"{Progress:F0}%";

    public string ElapsedText => TimeSpan.FromSeconds(ElapsedSeconds).ToString(@"mm\:ss");

    public string CloseButtonText => IsSyncing ? "Cancel" : "Close";

    partial void OnIsIndeterminateChanged(bool value) => OnPropertyChanged(nameof(PercentageText));

    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private async Task StartSyncAsync(CancellationToken cancellationToken = default)
    {
        IsSyncing = true;
        IsIndeterminate = true;
        Progress = 0;
        CompletedFiles = 0;
        TotalFiles = 0;
        SavedCount = 0;
        ElapsedSeconds = 0;
        StatusMessage = "Initializing local database...";
        _timer.Start();

        var progress = new Progress<ArchiveSyncProgress>(p =>
        {
            _ = _dispatcher.EnqueueAsync(() =>
            {
                IsIndeterminate = p.TotalFiles <= 0;
                Progress = p.Percentage;
                CompletedFiles = p.CompletedFiles;
                TotalFiles = p.TotalFiles;
                SavedCount = p.SavedCount;
                StatusMessage = p.Message;
            });
        });

        try
        {
            await _gitHubStorageService.SyncAsync(progress, cancellationToken);
            IsIndeterminate = false;
            Progress = 100;
            Messenger.Send(new RefreshWallpapersCompletedMessage());
        }
        catch (OperationCanceledException)
        {
            IsIndeterminate = false;
            StatusMessage = "Sync canceled.";
            _logger.LogInformation("用户取消了 GitHub 归档数据同步");
        }
        catch (Exception ex)
        {
            IsIndeterminate = false;
            StatusMessage = $"Sync failed: {ex.Message}";
            _logger.LogError(ex, "同步 GitHub 归档数据失败: {Message}", ex.Message);
        }
        finally
        {
            _timer.Stop();
            IsSyncing = false;
        }
    }
}
