// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Services.Contracts;
using CommunityToolkit.WinUI.Collections;

namespace BinggoWallpapers.Models;

public class WallpaperInfoSource(MarketInfoDto market, IManagementService managementService) : IIncrementalSource<WallpaperInfoDto>
{
    public async Task<IEnumerable<WallpaperInfoDto>> GetPagedItemsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken = default)
    {
        return await managementService.GetByMarketCodeAsync(market, pageIndex + 1, pageSize, cancellationToken: cancellationToken);
    }
}
