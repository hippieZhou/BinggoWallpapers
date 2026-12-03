// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core.Http.Options;

/// <summary>
/// 远端壁纸归档数据源配置。
/// 支持任意静态托管地址（如 http://localhost:5000、https://hippiezhou.github.io/、
/// https://raw.githubusercontent.com/hippieZhou/BinggoWallpapers/main 等）。
/// </summary>
public sealed class RemoteArchiveOptions
{
    public const string DefaultBaseUrl = "https://raw.githubusercontent.com/hippieZhou/BinggoWallpapers/main";

    /// <summary>
    /// 壁纸归档根地址。
    /// 示例：http://localhost:5000、https://hippiezhou.github.io/BinggoWallpapers、
    /// https://raw.githubusercontent.com/hippieZhou/BinggoWallpapers/main
    /// </summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// 归档子目录（默认 "archive"；如果 BaseUrl 已直接指向归档目录可留空 ""）
    /// </summary>
    public string ArchiveDirectory { get; set; } = "archive";

    /// <summary>
    /// 归档索引（文件列表）缓存时长（分钟）
    /// </summary>
    public int IndexCacheMinutes { get; set; } = 30;

    /// <summary>
    /// 拉取归档文件的最大并发数
    /// </summary>
    public int MaxConcurrentRequests { get; set; } = 6;

    /// <summary>
    /// 归档起始日期，仅在远端无索引（如静态站点未提供 index.json 或 GitHub API 限流）时按日期推算使用
    /// </summary>
    public DateOnly ArchiveStartDate { get; set; } = new(2025, 8, 26);

    /// <summary>
    /// 构建指定市场目录下的文件完整地址：{BaseUrl}/[{ArchiveDirectory}/]{marketFolder}/{fileName}
    /// </summary>
    public string BuildFileUrl(string marketFolder, string fileName)
    {
        var prefix = BuildMarketBaseUrl(marketFolder);
        return $"{prefix}{fileName.TrimStart('/')}";
    }

    /// <summary>
    /// 构建指定市场目录的基础地址（以 / 结尾）
    /// </summary>
    public string BuildMarketBaseUrl(string marketFolder)
    {
        var root = (string.IsNullOrWhiteSpace(BaseUrl) ? DefaultBaseUrl : BaseUrl.Trim()).TrimEnd('/');
        var archiveDir = ArchiveDirectory?.Trim().Trim('/');
        var market = marketFolder.Trim().Trim('/');

        return string.IsNullOrEmpty(archiveDir)
            ? $"{root}/{market}/"
            : $"{root}/{archiveDir}/{market}/";
    }

    /// <summary>
    /// 若 BaseUrl 为 raw.githubusercontent.com/{owner}/{repo}/{branch}，自动推导对应的 GitHub Git Trees API 索引地址；
    /// 否则返回 null（由客户端改为静态 index.json 或按日期回退）。
    /// </summary>
    public string? TryBuildGithubTreeIndexUrl(string marketFolder)
    {
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) ||
            !uri.Host.Equals("raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 3)
        {
            return null;
        }

        var owner = segments[0];
        var repo = segments[1];
        var branch = segments[2];
        var archiveDir = ArchiveDirectory?.Trim().Trim('/');
        var treePath = string.IsNullOrEmpty(archiveDir) ? marketFolder : $"{archiveDir}/{marketFolder}";

        return $"https://api.github.com/repos/{owner}/{repo}/git/trees/{branch}:{treePath}";
    }
}

public sealed class RemoteArchiveOptionsValidator : IValidateOptions<RemoteArchiveOptions>
{
    public ValidateOptionsResult Validate(string? name, RemoteArchiveOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.BaseUrl) ||
            !Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ValidateOptionsResult.Fail($"RemoteArchiveOptions.BaseUrl must be a valid HTTP/HTTPS URL: '{options.BaseUrl}'.");
        }

        if (options.MaxConcurrentRequests is < 1 or > 32)
        {
            return ValidateOptionsResult.Fail("RemoteArchiveOptions.MaxConcurrentRequests must be between 1 and 32.");
        }

        return ValidateOptionsResult.Success;
    }
}
