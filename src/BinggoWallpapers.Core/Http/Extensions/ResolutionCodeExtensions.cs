// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Frozen;
using System.Reflection;
using BinggoWallpapers.Core.Http.Attributes;
using BinggoWallpapers.Core.Http.Enums;

namespace BinggoWallpapers.Core.Http.Extensions;

public static class ResolutionCodeExtensions
{
    private static readonly FrozenDictionary<ResolutionCode, ResolutionInfoAttribute> _resolutionInfos;

    static ResolutionCodeExtensions()
    {
        var map = new Dictionary<ResolutionCode, ResolutionInfoAttribute>();
        foreach (var resolution in Enum.GetValues<ResolutionCode>())
        {
            var attr = typeof(ResolutionCode).GetField(resolution.ToString())?.GetCustomAttribute<ResolutionInfoAttribute>();
            if (attr is not null)
            {
                map[resolution] = attr;
            }
        }

        _resolutionInfos = map.ToFrozenDictionary();
    }

    private static ResolutionInfoAttribute? GetResolutionInfo(this ResolutionCode resolutionCode) =>
        _resolutionInfos.GetValueOrDefault(resolutionCode);

    public static string GetName(this ResolutionCode resolutionCode) =>
        resolutionCode.GetResolutionInfo()?.Name ?? resolutionCode.ToString();

    public static string GetSuffix(this ResolutionCode resolutionCode) =>
        resolutionCode.GetResolutionInfo()?.Suffix ?? string.Empty;

    public static (int width, int height) GetResolutionDimensions(this ResolutionCode resolution)
    {
        var info = resolution.GetResolutionInfo();
        return info is not null ? (info.Width, info.Height) : (0, 0);
    }
}
