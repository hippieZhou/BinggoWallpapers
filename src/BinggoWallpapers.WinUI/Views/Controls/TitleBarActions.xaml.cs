// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.ViewModels;
using BinggoWallpapers.WinUI.Views.Dialogs;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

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

            if (dialog.ShouldOpenSyncDialog)
            {
                var syncDialog = new ArchiveSyncDialog { XamlRoot = xamlRoot };
                await syncDialog.ShowAsync();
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
}
