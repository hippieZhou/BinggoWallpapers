// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.ObjectModel;
using BinggoWallpapers.Models;
using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.Models.Messages;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.Windows.Storage.Pickers;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace BinggoWallpapers.ViewModels;

public partial class SettingsViewModel : ObservableRecipient
{
    private readonly ILoggingSelectorService _loggingSelector;
    private readonly IImageCacheService _imageCacheService;
    private readonly IDownloadSelectorService _downloadSelector;
    private readonly ILanguageSelectorService _languageSelector;
    private readonly IThemeSelectorService _themeSelector;
    private readonly IMarketSelectorService _marketSelectorService;
    private readonly IStartupSelectorService _startupSelectorService;
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly SemaphoreSlim _startupLock = new(1, 1);
    private bool _isInitializing = true;

    public SettingsViewModel(
        ILoggingSelectorService loggingSelector,
        IImageCacheService imageCacheService,
        IDownloadSelectorService downloadSelector,
        ILanguageSelectorService languageSelector,
        IThemeSelectorService themeSelector,
        IMarketSelectorService marketSelectorService,
        IStartupSelectorService startupSelectorService,
        IMessenger messenger,
        ILogger<SettingsViewModel> logger) : base(messenger)
    {
        _loggingSelector = loggingSelector;
        _imageCacheService = imageCacheService;
        _downloadSelector = downloadSelector;
        _languageSelector = languageSelector;
        _themeSelector = themeSelector;
        _marketSelectorService = marketSelectorService;
        _startupSelectorService = startupSelectorService;
        _logger = logger;

        PicturesPath = _downloadSelector.DownloadPath;
        CachePath = _imageCacheService.CacheDirectory;
        CacheFileSizeInBytes = _imageCacheService.GetCacheSizeInBytes();
        LogFileSizeInBytes = _loggingSelector.FolderSizeInBytes;

        CurrentLanguage = _languageSelector.Language;
        CurrentTheme = _themeSelector.Theme;
        SelectedThemeIndex = CurrentTheme switch
        {
            ElementTheme.Light => 0,
            ElementTheme.Dark => 1,
            _ => 2
        };
        SelectedLanguageIndex = string.Equals(CurrentLanguage, "en-us", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        IsStartupEnabled = _startupSelectorService.IsEnabled;

        var markets = marketSelectorService.SupportedMarkets.Select(x => new MarketInfoModel(CurrentLanguage, x));
        Markets = new ObservableCollection<MarketInfoModel>(markets);
        CurrentMarket = Markets.FirstOrDefault(x => x.Meta == _marketSelectorService.Market);

        _isInitializing = false;
    }

    [ObservableProperty]
    public partial string CurrentLanguage { get; set; }

    [ObservableProperty]
    public partial ElementTheme CurrentTheme { get; set; }

    [ObservableProperty]
    public partial int SelectedThemeIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedLanguageIndex { get; set; }

    [ObservableProperty]
    public partial string PicturesPath { get; set; }

    public string CachePath { get; }

    [ObservableProperty]
    public partial long CacheFileSizeInBytes { get; set; }

    [ObservableProperty]
    public partial long LogFileSizeInBytes { get; set; }

    [ObservableProperty]
    public partial bool IsStartupEnabled { get; set; }

    public ObservableCollection<MarketInfoModel> Markets { get; }

    [ObservableProperty]
    public partial MarketInfoModel CurrentMarket { get; set; }

    public Action? RequestRestartConfirmation { get; set; }

    partial void OnIsStartupEnabledChanged(bool value)
    {
        if (_isInitializing)
        {
            return;
        }

        _ = ToggleStartupAsync(value);
    }

    private async Task ToggleStartupAsync(bool value)
    {
        await _startupLock.WaitAsync();
        try
        {
            _logger.LogInformation("开机自启动设置已更改: {IsEnabled}", value);
            await _startupSelectorService.ToggleAsync(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换开机自启动状态失败");
        }
        finally
        {
            var actual = _startupSelectorService.IsEnabled;
            if (actual != IsStartupEnabled)
            {
                _isInitializing = true;
                IsStartupEnabled = actual;
                _isInitializing = false;
            }

            _startupLock.Release();
        }
    }

    partial void OnSelectedThemeIndexChanged(int value)
    {
        var theme = value switch
        {
            0 => ElementTheme.Light,
            1 => ElementTheme.Dark,
            _ => ElementTheme.Default
        };

        if (CurrentTheme != theme)
        {
            SwitchThemeCommand.Execute(theme);
        }
    }

    partial void OnSelectedLanguageIndexChanged(int value)
    {
        var language = value == 1 ? "en-us" : "zh-cn";
        if (!string.Equals(CurrentLanguage, language, StringComparison.OrdinalIgnoreCase))
        {
            SwitchLanguageCommand.Execute(language);
        }
    }

    partial void OnCurrentMarketChanged(MarketInfoModel value)
    {
        if (_isInitializing || value is null || value.Meta == _marketSelectorService.Market)
        {
            return;
        }

        SwitchMarketCommand.Execute(value);
    }

    [RelayCommand]
    private async Task OnSwitchLanguage(string language)
    {
        if (string.Equals(CurrentLanguage, language, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            CurrentLanguage = language;
            await _languageSelector.SetLanguageAsync(language);
            RequestRestartConfirmation?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换应用语言失败: {Language}", language);
        }
    }

    [RelayCommand]
    private async Task OnSwitchTheme(ElementTheme param)
    {
        if (CurrentTheme == param)
        {
            return;
        }

        try
        {
            CurrentTheme = param;
            await _themeSelector.SetThemeAsync(param);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换应用主题失败: {Theme}", param);
        }
    }

    [RelayCommand]
    private async Task OnSwitchMarket(MarketInfoModel market)
    {
        if (market is null)
        {
            return;
        }

        try
        {
            await _marketSelectorService.SetMarketAsync(market.Meta);
            Messenger.Send(new RefreshWallpapersCompletedMessage());
            _logger.LogInformation("区域设置已更改: {MarketCode}", market.Meta.Code);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "切换区域设置失败");
        }
    }

    [RelayCommand]
    private async Task OnChangeDownloadFolder()
    {
        try
        {
            var folderPicker = new FolderPicker(App.MainWindow.AppWindow.Id)
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                ViewMode = PickerViewMode.List,
            };

            var result = await folderPicker.PickSingleFolderAsync();
            if (result is not null)
            {
                await _downloadSelector.SetDownloadPathAsync(result.Path);
                PicturesPath = _downloadSelector.DownloadPath;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "更改下载目录失败");
        }
    }

    [RelayCommand]
    private async Task OnResetDownloadFolder()
    {
        try
        {
            await _downloadSelector.SetDownloadPathAsync(AppInfo.DefaultPicturesPath);
            PicturesPath = _downloadSelector.DownloadPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重置下载目录失败");
        }
    }

    [RelayCommand]
    private async Task OnCacheCleanUp()
    {
        try
        {
            await _imageCacheService.ClearAsync();
            CacheFileSizeInBytes = _imageCacheService.GetCacheSizeInBytes();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清理图片缓存失败");
        }
    }

    [RelayCommand]
    private void OnLogCleanUp()
    {
        _loggingSelector.CleanUpOldLogs();
        LogFileSizeInBytes = _loggingSelector.FolderSizeInBytes;
    }

    [RelayCommand]
    private async Task OnOpenFolder(string path)
    {
        try
        {
            await Launcher.LaunchFolderPathAsync(path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开文件夹失败: {Path}", path);
        }
    }

    [RelayCommand]
    private void OnCloneRepo(string args)
    {
        var package = new DataPackage();
        package.SetText(args);
        Clipboard.SetContent(package);
    }

    [RelayCommand]
    private async Task OnBugRequest()
    {
        try
        {
            var subject = "缤果壁纸（BinggoWallpapers）客户反馈";

            var body =
        @$"您好，

我想反馈以下问题：
【请填写问题描述】

设备信息：
- System Version: {AppInfo.OSVersion}
- Application Version: {AppInfo.AppVersion}
- WindowsAppSDK Version:{AppInfo.WinAppSdkRuntimeDetails}

谢谢！";
            var email = "hippiezhou@outlook.com";
            var encodedSubject = Uri.EscapeDataString(subject);
            var encodedBody = Uri.EscapeDataString(body);
            var mailtoUri = new Uri($"mailto:{email}?subject={encodedSubject}&body={encodedBody}");
            await Launcher.LaunchUriAsync(mailtoUri);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开反馈邮件失败");
        }
    }
}
