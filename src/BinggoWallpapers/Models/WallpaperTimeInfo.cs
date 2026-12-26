// Copyright (c) hippieZhou. All rights reserved.

namespace BinggoWallpapers.Models;

/// <summary>
/// 时间信息类
/// </summary>
public sealed class WallpaperTimeInfo
{
    /// <summary>
    /// 原始开始日期 (YYYYMMDD)
    /// </summary>
    public DateOnly StartDate { get; set; }

    /// <summary>
    /// 原始完整开始时间 (YYYYMMDDHHMM)
    /// </summary>
    public DateTime FullStartDateTime { get; set; }

    /// <summary>
    /// 原始结束日期 (YYYYMMDD)
    /// </summary>
    public DateOnly EndDate { get; set; }
}
