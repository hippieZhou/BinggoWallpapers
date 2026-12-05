// Copyright (c) hippieZhou. All rights reserved.

using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core.Http.Options;

/// <summary>
/// 远端壁纸归档数据源配置。
/// 支持任意静态托管地址（默认 https://hippiezhou.github.io/BinggoWallpapers，
/// 也可在 appsettings.json 中切换为 http://localhost:5000 等本地服务）。
/// </summary>
public sealed class RemoteArchiveOptions
{
    public const string DefaultBaseUrl = "https://hippiezhou.github.io/BinggoWallpapers";

    /// <summary>
    /// 壁纸归档根地址。
    /// 示例：https://hippiezhou.github.io/BinggoWallpapers、http://localhost:5000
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
    /// 壁纸图片的最大并发下载数
    /// </summary>
    public int MaxConcurrentDownloads { get; set; } = 3;

    /// <summary>
    /// 构建指定市场目录下的文件完整地址：{BaseUrl}/[{ArchiveDirectory}/]{marketFolder}/{fileName}
    /// </summary>
    public string BuildFileUrl(string marketFolder, string fileName)
    {
        var root = (string.IsNullOrWhiteSpace(BaseUrl) ? DefaultBaseUrl : BaseUrl.Trim()).TrimEnd('/');
        var archiveDir = ArchiveDirectory?.Trim().Trim('/');
        var market = marketFolder.Trim().Trim('/');
        var file = fileName.TrimStart('/');

        return string.IsNullOrEmpty(archiveDir)
            ? $"{root}/{market}/{file}"
            : $"{root}/{archiveDir}/{market}/{file}";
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

        if (options.MaxConcurrentDownloads is < 1 or > 16)
        {
            return ValidateOptionsResult.Fail("RemoteArchiveOptions.MaxConcurrentDownloads must be between 1 and 16.");
        }

        return ValidateOptionsResult.Success;
    }
}
