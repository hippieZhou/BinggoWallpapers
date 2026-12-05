// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Services;
using CommunityToolkit.WinUI.Collections;

namespace BinggoWallpapers.WinUI.Models;

public class WallpaperInfoSource(MarketInfoDto market, IManagementService managementService) : IIncrementalSource<WallpaperInfoDto>
{
    public async Task<IEnumerable<WallpaperInfoDto>> GetPagedItemsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken = default)
    {
        return await managementService.GetByMarketCodeAsync(market, pageIndex + 1, pageSize, cancellationToken: cancellationToken);
    }
}
