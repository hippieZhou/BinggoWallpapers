// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Extensions;
using BinggoWallpapers.Core.Http.Models;

namespace BinggoWallpapers.Core.Mappers;

public static class WallpaperMapper
{
    public static WallpaperInfoDto MapToDto(WallpaperInfoStorage wallpaperInfo, MarketCode marketCode, Guid id)
    {
        ArgumentNullException.ThrowIfNull(wallpaperInfo);

        var timeInfo = wallpaperInfo.TimeInfo;

        return new WallpaperInfoDto(
            Id: id,
            Hash: wallpaperInfo.Hash,
            Startdate: timeInfo?.StartDate,
            Enddate: timeInfo?.EndDate,
            Fullstartdate: timeInfo?.FullStartDateTime,
            Market: MapToMarketDto(marketCode),
            Title: wallpaperInfo.Title ?? string.Empty,
            Copyright: wallpaperInfo.Copyright ?? string.Empty,
            CopyrightOnly: wallpaperInfo.CopyrightOnly ?? string.Empty,
            CopyrightLink: FormatCopyrightLink(wallpaperInfo.CopyrightLink),
            Caption: wallpaperInfo.Caption ?? string.Empty,
            Description: wallpaperInfo.Description,
            Url: GetBestResolutionUrl(wallpaperInfo.ImageResolutions)
        );
    }

    public static MarketInfoDto MapToMarketDto(MarketCode marketCode) => new(marketCode);

    public static ResolutionInfoDto ResolutionInfoDto(ResolutionCode resolutionCode)
    {
        var (width, height) = resolutionCode.GetResolutionDimensions();
        return new ResolutionInfoDto(
            Code: resolutionCode,
            Name: resolutionCode.GetName(),
            Suffix: $"{width}x{height}"
        );
    }

    private static string FormatCopyrightLink(string? copyrightLink)
    {
        if (string.IsNullOrWhiteSpace(copyrightLink))
        {
            return string.Empty;
        }

        if (Uri.TryCreate(copyrightLink, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return copyrightLink;
        }

        return $"{HTTPConstants.BingBaseUrl}{copyrightLink}";
    }

    private static string GetBestResolutionUrl(List<ImageResolution> resolutions)
    {
        return resolutions is not { Count: > 0 }
            ? string.Empty
            : (resolutions.FirstOrDefault(x => x.Resolution == ResolutionCode.HD) ?? resolutions[0]).Url;
    }
}
