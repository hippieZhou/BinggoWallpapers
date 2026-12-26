// Copyright (c) hippieZhou. All rights reserved.

using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BinggoWallpapers.Models.Enums;
using BinggoWallpapers.Infrastructure.Extensions;
using BinggoWallpapers.Configuration;
using BinggoWallpapers.Infrastructure.Helpers;

namespace BinggoWallpapers.Infrastructure.Network.Impl;

public sealed class GithubArchiveClient(
    HttpClient httpClient,
    IOptions<RemoteArchiveOptions> options,
    ILogger<GithubArchiveClient> logger) : IGithubArchiveClient
{
    private const string IndexFileName = "index.json";

    public async Task<IReadOnlyList<string>> GetArchiveFileNamesAsync(MarketCode marketCode, CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        var indexUrl = opts.BuildFileUrl(marketCode.GetMarketCode(), IndexFileName);

        using var response = await httpClient.GetAsync(indexUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var indexJson = await response.Content.ReadAsStringAsync(cancellationToken);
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
