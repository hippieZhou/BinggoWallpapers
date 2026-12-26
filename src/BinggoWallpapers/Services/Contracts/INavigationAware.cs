// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Services.Contracts;

public interface INavigationAware
{
    void OnNavigatedTo(object parameter);

    void OnNavigatedFrom();
}
