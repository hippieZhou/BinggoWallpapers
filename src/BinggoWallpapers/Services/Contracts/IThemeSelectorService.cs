// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.UI.Xaml;

namespace BinggoWallpapers.Services.Contracts;

public interface IThemeSelectorService
{
    ElementTheme Theme
    {
        get;
    }

    Task InitializeAsync();

    Task SetThemeAsync(ElementTheme theme);

    Task SetRequestedThemeAsync();
}
