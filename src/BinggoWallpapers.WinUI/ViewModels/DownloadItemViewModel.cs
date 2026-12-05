// Copyright (c) hippieZhou. All rights reserved.

using System.Diagnostics;
using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Windows.Storage;
using Windows.System;

namespace BinggoWallpapers.WinUI.ViewModels;

/// <summary>
/// 单个下载任务的 ViewModel（参照 Edge 浏览器下载项交互）
/// </summary>
public partial class DownloadItemViewModel : ObservableObject
{
    private readonly DownloadInfoDto _downloadInfo;
    private readonly IDownloadService _downloadService;
    private readonly Func<Guid, Task> _removeCallback;
    private readonly ILogger _logger;

    public DownloadItemViewModel(
        DownloadInfoDto downloadInfo,
        IDownloadService downloadService,
        Func<Guid, Task> removeCallback,
        ILogger logger)
    {
        _downloadInfo = downloadInfo;
        _downloadService = downloadService;
        _removeCallback = removeCallback;
        _logger = logger;

        UpdateFromDto();
    }

    public Guid DownloadId => _downloadInfo.DownloadId;

    public string Title => string.IsNullOrWhiteSpace(_downloadInfo.Wallpaper?.Title)
        ? _downloadInfo.FileName
        : _downloadInfo.Wallpaper.Title;

    public string ThumbnailUrl => _downloadInfo.Wallpaper?.Url ?? string.Empty;

    public string ResolutionName => _downloadInfo.Resolution?.Name ?? string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial double Progress { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial double DownloadSpeed { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial long BytesDownloaded { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial long TotalBytes { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    [NotifyPropertyChangedFor(nameof(IsCompleted))]
    [NotifyPropertyChangedFor(nameof(CanRetry))]
    [NotifyPropertyChangedFor(nameof(CanRemove))]
    [NotifyPropertyChangedFor(nameof(IsFailed))]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial DownloadStatus Status { get; set; } = DownloadStatus.Waiting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusSummary))]
    public partial string? ErrorMessage { get; set; }

    public bool IsActive => Status is DownloadStatus.Waiting or DownloadStatus.InProgress;

    public bool IsCompleted => Status == DownloadStatus.Completed;

    public bool CanRetry => Status is DownloadStatus.Failed or DownloadStatus.Canceled;

    public bool CanRemove => !IsActive;

    public bool IsFailed => Status == DownloadStatus.Failed;

    public string StatusSummary => Status switch
    {
        DownloadStatus.Waiting => "Waiting...",
        DownloadStatus.InProgress => BuildProgressSummary(),
        DownloadStatus.Completed => TotalBytes > 0
            ? $"{FormatBytes(TotalBytes)} · Completed"
            : "Completed",
        DownloadStatus.Canceled => "Canceled",
        DownloadStatus.Failed => string.IsNullOrWhiteSpace(ErrorMessage) ? "Failed" : $"Failed · {ErrorMessage}",
        _ => string.Empty
    };

    public void UpdateFromDto()
    {
        if (Status != _downloadInfo.Status)
        {
            Status = _downloadInfo.Status;
        }

        if (Math.Abs(Progress - _downloadInfo.ProgressPercentage) > 0.1)
        {
            Progress = _downloadInfo.ProgressPercentage;
        }

        if (BytesDownloaded != _downloadInfo.BytesDownloaded)
        {
            BytesDownloaded = _downloadInfo.BytesDownloaded;
        }

        if (TotalBytes != _downloadInfo.TotalBytes)
        {
            TotalBytes = _downloadInfo.TotalBytes;
        }

        if (Math.Abs(DownloadSpeed - _downloadInfo.DownloadSpeed) > 1)
        {
            DownloadSpeed = _downloadInfo.DownloadSpeed;
        }

        if (ErrorMessage != _downloadInfo.ErrorMessage)
        {
            ErrorMessage = _downloadInfo.ErrorMessage;
        }
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        var filePath = _downloadInfo.FilePath;
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(filePath);
            await Launcher.LaunchFileAsync(file);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开已下载壁纸失败: {FilePath}", filePath);
        }
    }

    [RelayCommand]
    private void ShowInFolder()
    {
        var filePath = _downloadInfo.FilePath;
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{filePath}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "在文件夹中显示壁纸失败: {FilePath}", filePath);
        }
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        try
        {
            await _downloadService.CancelDownloadAsync(DownloadId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "取消下载任务失败: {DownloadId}", DownloadId);
        }
    }

    [RelayCommand]
    private async Task RetryAsync()
    {
        if (!CanRetry)
        {
            return;
        }

        try
        {
            await _removeCallback(DownloadId);
            await _downloadService.DownloadAsync(_downloadInfo.Wallpaper, _downloadInfo.Resolution);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重试下载任务失败: {DownloadId}", DownloadId);
        }
    }

    [RelayCommand]
    private async Task RemoveAsync()
    {
        try
        {
            await _removeCallback(DownloadId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "移除下载记录失败: {DownloadId}", DownloadId);
        }
    }

    private string BuildProgressSummary()
    {
        var parts = new List<string>(3) { $"{Progress:F0}%" };
        if (TotalBytes > 0)
        {
            parts.Add($"{FormatBytes(BytesDownloaded)} / {FormatBytes(TotalBytes)}");
        }

        if (DownloadSpeed > 0)
        {
            parts.Add($"{FormatBytes((long)DownloadSpeed)}/s");
        }

        return string.Join(" · ", parts);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        double value = bytes / 1024.0;
        if (value < 1024)
        {
            return $"{value:F1} KB";
        }

        value /= 1024.0;
        if (value < 1024)
        {
            return $"{value:F1} MB";
        }

        value /= 1024.0;
        return $"{value:F2} GB";
    }
}
