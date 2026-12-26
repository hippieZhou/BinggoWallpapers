// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Models.Dtos;

namespace BinggoWallpapers.Services.Contracts;

public interface ILanguageSelectorService
{
    string Language
    {
        get;
    }

    Task InitializeAsync();

    Task SetLanguageAsync(string language);
    Task SetRequestedLanguageAsync();

    string GetMarketDisplayName(MarketInfoDto marketInfo);
}
