// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.Views.Dialogs;

public sealed partial class SettingsDialog : ContentDialog
{
    public SettingsViewModel ViewModel { get; }

    public bool ShouldPromptRestart { get; private set; }

    public SettingsDialog()
    {
        ViewModel = App.GetService<SettingsViewModel>();
        ViewModel.RequestRestartConfirmation = () =>
        {
            ShouldPromptRestart = true;
            Hide();
        };
        InitializeComponent();
    }
}
