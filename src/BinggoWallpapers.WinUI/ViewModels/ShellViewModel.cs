// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.WinUI.Selectors;
using BinggoWallpapers.WinUI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace BinggoWallpapers.WinUI.ViewModels;

public partial class ShellViewModel(
    INavigationService navigationService,
    ITrayIconSelectorService trayIconSelectorService) : ObservableRecipient
{
    [ObservableProperty]
    public partial bool IsBackEnabled { get; set; }

    public bool IsTrayIconEnabled => trayIconSelectorService.IsEnabled;

    internal void Initialize(Frame navFrame)
    {
        navigationService.Frame = navFrame;
        navigationService.Navigated += OnNavigated;
        IsActive = true;
    }

    private void OnNavigated(object sender, NavigationEventArgs e)
    {
        IsBackEnabled = navigationService.CanGoBack;
    }

    [RelayCommand]
    private void OnBackRequested()
    {
        navigationService.GoBack();
    }
}
