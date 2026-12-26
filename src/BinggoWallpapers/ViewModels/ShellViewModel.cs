// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Services.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace BinggoWallpapers.ViewModels;

public partial class ShellViewModel(INavigationService navigationService) : ObservableObject
{
    [ObservableProperty]
    public partial bool IsBackEnabled { get; set; }

    internal void Initialize(Frame navFrame)
    {
        navigationService.Frame = navFrame;
        navigationService.Navigated += OnNavigated;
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
