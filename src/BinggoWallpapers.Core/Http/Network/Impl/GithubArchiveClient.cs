// Copyright (c) hippieZhou. All rights reserved.

using System.Net;
using BinggoWallpapers.Core.Helpers;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Extensions;
using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core.Http.Network.Impl;

public sealed class GithubArchiveClient(
    HttpClient httpClient,
    IOptions<RemoteArchiveOptions> options,
    ILogger<GithubArchiveClient> logger) : IGithubArchiveClient
{
    private const string GithubJsonMediaType = "application/vnd.github+json";

    public async Task<IReadOnlyList<string>> GetArchiveFileNamesAsync(MarketCode marketCode, CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        var marketFolder = marketCode.GetMarketCode();

        // 1. 当 BaseUrl 指向 raw.githubusercontent.com 时，使用 GitHub Git Trees API 获取完整文件索引
        var githubTreeUrl = opts.TryBuildGithubTreeIndexUrl(marketFolder);
        if (githubTreeUrl is not null)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, githubTreeUrl);
            request.Headers.Accept.ParseAdd(GithubJsonMediaType);

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var tree = Json.ToObject<GithubTreeResponse>(json);
            if (tree?.Truncated == true)
            {
                logger.LogWarning("{MarketFolder} 的远端归档索引被截断，部分历史壁纸可能无法显示", marketFolder);
            }

            return tree?.Tree?
                .Where(item => item.Type == "blob" && item.Path?.EndsWith(".json", StringComparison.OrdinalIgnoreCase) == true)
                .Select(item => item.Path)
                .ToArray() ?? [];
        }

        // 2. 自定义静态站点（如 http://localhost:5000 或 https://hippiezhou.github.io/）尝试读取 index.json，不存在时交由上层按日期回退
        var indexUrl = opts.BuildFileUrl(marketFolder, "index.json");
        using var indexResponse = await httpClient.GetAsync(indexUrl, cancellationToken);
        if (indexResponse.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"Static archive index not found: {indexUrl}");
        }

        indexResponse.EnsureSuccessStatusCode();

        var indexJson = await indexResponse.Content.ReadAsStringAsync(cancellationToken);
        var files = Json.ToObject<string[]>(indexJson);
        return files?
            .Where(name => !string.IsNullOrWhiteSpace(name) && name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .ToArray() ?? [];
    }

    public async Task<string> GetArchiveFileContentAsync(MarketCode marketCode, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var opts = options.Value;
        var url = opts.BuildFileUrl(marketCode.GetMarketCode(), fileName);

        using var response = await httpClient.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogDebug("远端归档文件不存在: {Url}", url);
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
}
