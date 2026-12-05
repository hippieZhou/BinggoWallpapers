using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Http.Extensions;

namespace BinggoWallpapers.WinUI.Models;

public class MarketInfoModel(string region, MarketInfoDto meta)
{
    public MarketInfoDto Meta { get; } = meta;

    public string DisplayName => ToString();

    public string Code => Meta.Code.GetMarketCode();

    public override string ToString()
    {
        return string.Equals(region, "zh-CN", StringComparison.OrdinalIgnoreCase) ? Meta.CN : Meta.EN;
    }
}
