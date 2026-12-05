// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Enums;

namespace BinggoWallpapers.Core.Http.Network;

/// <summary>
/// 远端壁纸归档客户端
/// 归档结构：{ArchiveDirectory}/{MarketCode}/{yyyy-MM-dd}.json
/// </summary>
public interface IGithubArchiveClient
{
    /// <summary>
    /// 获取指定市场归档目录下的全部文件名（如 2025-08-26.json）。
    /// 基于 Git Trees API，单次请求即可获取整个目录，不受 Contents API 1000 条的限制。
    /// </summary>
    Task<IReadOnlyList<string>> GetArchiveFileNamesAsync(MarketCode marketCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取指定归档文件的原始 JSON 内容，文件不存在时返回 null。
    /// </summary>
    Task<string> GetArchiveFileContentAsync(MarketCode marketCode, string fileName, CancellationToken cancellationToken = default);
}
