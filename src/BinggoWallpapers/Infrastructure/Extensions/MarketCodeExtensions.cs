// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Frozen;
using System.Reflection;
using BinggoWallpapers.Models.Attributes;
using BinggoWallpapers.Models.Enums;

namespace BinggoWallpapers.Infrastructure.Extensions;

/// <summary>
/// MarketCode 扩展方法（使用 FrozenDictionary 缓存特性元数据，避免重复反射）
/// </summary>
public static class MarketCodeExtensions
{
    private static readonly FrozenDictionary<MarketCode, MarketInfoAttribute> _marketInfos;

    static MarketCodeExtensions()
    {
        var infoMap = new Dictionary<MarketCode, MarketInfoAttribute>();

        foreach (var market in Enum.GetValues<MarketCode>())
        {
            var attr = typeof(MarketCode).GetField(market.ToString())?.GetCustomAttribute<MarketInfoAttribute>();
            if (attr is not null)
            {
                infoMap[market] = attr;
            }
        }

        _marketInfos = infoMap.ToFrozenDictionary();
    }

    private static MarketInfoAttribute? GetMarketInfo(this MarketCode marketCode) =>
        _marketInfos.GetValueOrDefault(marketCode);

    public static string GetMarketCode(this MarketCode marketCode) =>
        marketCode.GetMarketInfo()?.Code ?? marketCode.ToString();

    public static string GetMarketCNName(this MarketCode marketCode) =>
        marketCode.GetMarketInfo()?.CN ?? marketCode.ToString();

    public static string GetMarketENName(this MarketCode marketCode) =>
        marketCode.GetMarketInfo()?.EN ?? marketCode.ToString();

    public static string GetMarketFlag(this MarketCode marketCode) =>
        marketCode.GetMarketInfo()?.Flag ?? "🏳️";
}
