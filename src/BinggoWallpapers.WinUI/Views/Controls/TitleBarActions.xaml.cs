// Copyright (c) hippieZhou. All rights reserved.

using System.Diagnostics;
using BinggoWallpapers.WinUI.ViewModels;
using BinggoWallpapers.WinUI.Views.Dialogs;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Core;

namespace BinggoWallpapers.WinUI.Views.Controls;

public sealed partial class TitleBarActions : UserControl
{
    private bool _isSettingsDialogOpen;

    public DownloadsViewModel ViewModel { get; }

    public TitleBarActions()
    {
        ViewModel = App.GetService<DownloadsViewModel>();
        InitializeComponent();
    }

    private async void OnSettingsClicked(object sender, RoutedEventArgs e)
    {
        QuickActionsFlyout.Hide();

        if (_isSettingsDialogOpen)
        {
            return;
        }

        _isSettingsDialogOpen = true;
        try
        {
            var xamlRoot = XamlRoot ?? App.MainWindow.Content.XamlRoot;
            var dialog = new SettingsDialog { XamlRoot = xamlRoot };
            await dialog.ShowAsync();

            if (dialog.ShouldPromptRestart)
            {
                await PromptRestartAsync(xamlRoot, dialog.ViewModel.CurrentTheme);
            }
        }
        catch (Exception ex)
        {
            App.GetService<ILogger<TitleBarActions>>().LogError(ex, "打开设置弹框失败: {Message}", ex.Message);
        }
        finally
        {
            _isSettingsDialogOpen = false;
        }
    }

    private static async Task PromptRestartAsync(XamlRoot xamlRoot, ElementTheme theme)
    {
        var restartDialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            RequestedTheme = theme,
            Title = "RestartDialog_Title".GetLocalized(),
            Content = "RestartDialog_Content".GetLocalized(),
            PrimaryButtonText = "RestartDialog_PrimaryButton".GetLocalized(),
            CloseButtonText = "RestartDialog_CloseButton".GetLocalized(),
            DefaultButton = ContentDialogButton.Primary,
            Style = Application.Current.Resources["DefaultContentDialogStyle"] as Style,
        };

        var result = await restartDialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            RestartApplication();
        }
    }

    private static void RestartApplication()
    {
        var restartError = AppInstance.Restart(string.Empty);
        if (restartError != AppRestartFailureReason.RestartPending)
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath))
            {
                Process.Start(new ProcessStartInfo(processPath) { UseShellExecute = true });
            }

            Application.Current.Exit();
        }
    }
}
