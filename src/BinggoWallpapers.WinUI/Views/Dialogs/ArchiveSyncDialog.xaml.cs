// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.WinUI.Views.Dialogs;

public sealed partial class ArchiveSyncDialog : ContentDialog
{
    public ArchiveSyncViewModel ViewModel { get; }

    public ArchiveSyncDialog()
    {
        ViewModel = App.GetService<ArchiveSyncViewModel>();
        InitializeComponent();
    }

    private void OnOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        ViewModel.StartSyncCommand.Execute(null);
    }

    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (ViewModel.IsSyncing)
        {
            ViewModel.StartSyncCancelCommand.Execute(null);
        }
    }
}
