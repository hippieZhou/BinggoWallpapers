// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Models.Dtos;

namespace BinggoWallpapers.Services.Contracts;

public interface IMarketSelectorService
{
    IReadOnlyList<MarketInfoDto> SupportedMarkets { get; }
    MarketInfoDto Market { get; }
    Task InitializeAsync();
    Task SetMarketAsync(MarketInfoDto market);
}
