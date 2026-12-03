// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Frozen;
using System.Reflection;
using BinggoWallpapers.Core.Http.Attributes;
using BinggoWallpapers.Core.Http.Enums;

namespace BinggoWallpapers.Core.Http.Extensions;

/// <summary>
/// MarketCode 扩展方法（使用 FrozenDictionary 缓存特性元数据，避免重复反射）
/// </summary>
public static class MarketCodeExtensions
{
    private static readonly FrozenDictionary<MarketCode, MarketInfoAttribute> _marketInfos;
    private static readonly FrozenDictionary<string, MarketCode> _codeToMarket;

    static MarketCodeExtensions()
    {
        var infoMap = new Dictionary<MarketCode, MarketInfoAttribute>();
        var reverseMap = new Dictionary<string, MarketCode>(StringComparer.OrdinalIgnoreCase);

        foreach (var market in Enum.GetValues<MarketCode>())
        {
            var attr = typeof(MarketCode).GetField(market.ToString())?.GetCustomAttribute<MarketInfoAttribute>();
            if (attr is not null)
            {
                infoMap[market] = attr;
                reverseMap[attr.Code] = market;
            }
        }

        _marketInfos = infoMap.ToFrozenDictionary();
        _codeToMarket = reverseMap.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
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

    public static string GetLanguageCodeFromMarket(this MarketCode marketCode) =>
        marketCode.GetMarketCode();

    public static MarketCode GetMarketFromLanguageCode(this string languageCode) =>
        !string.IsNullOrWhiteSpace(languageCode) && _codeToMarket.TryGetValue(languageCode, out var market)
            ? market
            : MarketCode.UnitedStates;

    /// <summary>
    /// 从市场代码获取简化语言代码（用于 API 的 setlang 参数，如 zh-CN -> zh）
    /// </summary>
    public static string GetSimpleLanguageCode(this MarketCode marketCode)
    {
        var code = marketCode.GetMarketCode();
        var dashIndex = code.IndexOf('-');
        return dashIndex > 0 ? code[..dashIndex] : "en";
    }
}
