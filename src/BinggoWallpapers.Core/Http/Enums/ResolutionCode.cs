// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Attributes;

namespace BinggoWallpapers.Core.Http.Enums;

/// <summary>
/// API 请求与归档支持的分辨率类型
/// </summary>
public enum ResolutionCode
{
    /// <summary>
    /// HD - 1366x768
    /// </summary>
    [ResolutionInfo("HD", "_1366x768.jpg", 1366, 768)]
    HD,

    /// <summary>
    /// Full HD - 1920x1080
    /// </summary>
    [ResolutionInfo("FullHD", "_1920x1080.jpg", 1920, 1080)]
    FullHD,

    /// <summary>
    /// WUXGA - 1920x1200 (16:10)
    /// </summary>
    [ResolutionInfo("WUXGA", "_1920x1200.jpg", 1920, 1200)]
    WUXGA,

    /// <summary>
    /// Ultra HD (4K) - 3840x2160
    /// </summary>
    [ResolutionInfo("UHD", "_UHD.jpg", 3840, 2160)]
    UHD,

    /// <summary>
    /// Mobile - 1080x1920 (9:16)
    /// </summary>
    [ResolutionInfo("Mobile", "_1080x1920.jpg", 1080, 1920)]
    Mobile
}
