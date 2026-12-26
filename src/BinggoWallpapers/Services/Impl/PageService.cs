// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Services.Contracts;
using BinggoWallpapers.ViewModels;
using BinggoWallpapers.Views.Pages;
using CommunityToolkit.Mvvm.ComponentModel;

using Microsoft.UI.Xaml.Controls;

namespace BinggoWallpapers.Services.Impl;

public class PageService : IPageService
{
    private readonly Dictionary<string, Type> _pages = [];

    public PageService()
    {
        Configure<HomeViewModel, HomePage>();
        Configure<DetailViewModel, DetailPage>();
    }

    public Type GetPageType(string key)
    {
        if (!_pages.TryGetValue(key, out var pageType))
        {
            throw new ArgumentException($"Page not found: {key}. Did you forget to call PageService.Configure?");
        }

        return pageType;
    }

    private void Configure<VM, V>()
        where VM : ObservableObject
        where V : Page
    {
        var key = typeof(VM).FullName!;
        if (_pages.ContainsKey(key))
        {
            throw new ArgumentException($"The key {key} is already configured in PageService");
        }

        var type = typeof(V);
        if (_pages.ContainsValue(type))
        {
            throw new ArgumentException($"This type is already configured with key {_pages.First(p => p.Value == type).Key}");
        }

        _pages.Add(key, type);
    }
}
