using BinggoWallpapers.Models.Dtos;

namespace BinggoWallpapers.Models;

public class MarketInfoModel(string region, MarketInfoDto meta)
{
    public MarketInfoDto Meta { get; } = meta;

    public string DisplayName => ToString();

    public override string ToString()
    {
        return string.Equals(region, "zh-CN", StringComparison.OrdinalIgnoreCase) ? Meta.CN : Meta.EN;
    }
}
