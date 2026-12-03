// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Helpers;
using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Network;
using BinggoWallpapers.Core.Http.Options;
using BinggoWallpapers.Core.Mappers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core.Services.Impl;

/// <summary>
/// 基于远端 GitHub 仓库归档（archive/{MarketCode}/{yyyy-MM-dd}.json）的壁纸管理服务实现。
/// <para>
/// 1. 通过 Git Trees API 一次性获取某个市场的归档索引（文件列表），并在内存中缓存；
/// 2. 按需（分页）并发从 raw.githubusercontent.com（或配置的镜像）拉取归档文件，文件内容按会话缓存；
/// 3. 当 GitHub API 不可用（如触发匿名限流）时，自动降级为按日期推算文件名直接拉取。
/// </para>
/// 无需本地数据库与同步过程，可显著加速客户端首屏数据获取。
/// </summary>
public sealed class RemoteManagementService(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<RemoteArchiveOptions> options,
    ILogger<RemoteManagementService> logger) : IManagementService
{
    private const string ArchiveFileDateFormat = "yyyy-MM-dd";
    private const string ArchiveFileExtension = ".json";

    /// <summary>
    /// 查找最新壁纸时最多向前尝试的天数
    /// </summary>
    private const int LatestLookupLimit = 7;

    /// <summary>
    /// 降级索引的缓存时长，过期后会重新尝试 GitHub API
    /// </summary>
    private static readonly TimeSpan _fallbackIndexCacheDuration = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<MarketCode, Lazy<Task<ArchiveIndex>>> _indexes = new();
    private readonly ConcurrentDictionary<string, RemoteWallpaper> _wallpapers = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _missingFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, string> _details = new();
    private readonly SemaphoreSlim _throttler = new(Math.Max(1, options.Value.MaxConcurrentRequests));

    /// <summary>
    /// 远端数据由仓库的定时任务收集，客户端无需执行收集流程；
    /// 这里仅清除索引缓存，使后续查询重新拉取最新的远端索引。
    /// </summary>
    public Task RunCollectionAsync(CancellationToken cancellationToken = default)
    {
        _indexes.Clear();
        _missingFiles.Clear();
        logger.LogInformation("已清除远端归档索引缓存，后续查询将重新获取最新数据");
        return Task.CompletedTask;
    }

    public async Task<WallpaperInfoDto> GetLatestAsync(MarketInfoDto market, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(market);

        var marketCode = market.Code;

        try
        {
            logger.LogInformation("正在从远端仓库获取 {MarketCode} 的最新壁纸信息", marketCode);
            var index = await GetIndexAsync(marketCode, cancellationToken);

            foreach (var date in index.Dates.Take(LatestLookupLimit))
            {
                var wallpaper = await GetWallpaperAsync(marketCode, date, cancellationToken);
                if (wallpaper is not null)
                {
                    logger.LogInformation("成功从远端仓库获取 {MarketCode} 的最新壁纸信息: {Date}", marketCode, date);
                    return wallpaper.Dto;
                }
            }

            logger.LogWarning("远端仓库中未找到 {MarketCode} 的最新壁纸信息", marketCode);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "从远端仓库获取 {MarketCode} 最新壁纸信息时发生错误: {Message}", marketCode, ex.Message);
            throw;
        }
    }

    public async Task<IEnumerable<WallpaperInfoDto>> GetByMarketCodeAsync(
        MarketInfoDto market,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(market);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber, nameof(pageNumber));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize, nameof(pageSize));

        var marketCode = market.Code;

        try
        {
            logger.LogInformation("正在从远端仓库获取 {MarketCode} 的壁纸信息，页码: {PageNumber}，页大小: {PageSize}",
                marketCode, pageNumber, pageSize);

            var index = await GetIndexAsync(marketCode, cancellationToken);
            var skip = (long)(pageNumber - 1) * pageSize;
            if (skip >= index.Dates.Count)
            {
                return [];
            }

            var dates = index.Dates.Skip((int)skip).Take(pageSize);
            var wallpapers = await Task.WhenAll(dates.Select(date => GetWallpaperAsync(marketCode, date, cancellationToken)));
            var result = wallpapers.Where(w => w is not null).Select(w => w.Dto).ToArray();

            logger.LogInformation("成功从远端仓库获取 {MarketCode} 的 {Count} 条壁纸信息", marketCode, result.Length);
            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "从远端仓库获取 {MarketCode} 壁纸信息时发生错误: {Message}", marketCode, ex.Message);
            throw;
        }
    }

    public Task<IEnumerable<MarketInfoDto>> GetSupportedMarketCodesAsync(CancellationToken cancellationToken = default)
    {
        var marketCodes = HTTPConstants.GetSupportedMarketCodes();
        return Task.FromResult<IEnumerable<MarketInfoDto>>(marketCodes.Select(WallpaperMapper.MapToMarketDto).ToArray());
    }

    public Task<IEnumerable<ResolutionInfoDto>> GetSupportedResolutionsAsync(CancellationToken cancellationToken = default)
    {
        var resolutionCodes = HTTPConstants.GetSupportedResolutions();
        return Task.FromResult<IEnumerable<ResolutionInfoDto>>(resolutionCodes.Select(WallpaperMapper.ResolutionInfoDto).ToArray());
    }

    public Task<string> GetMoreDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_details.TryGetValue(id, out var json) ? json : string.Empty);
    }

    #region Archive index

    private async Task<ArchiveIndex> GetIndexAsync(MarketCode marketCode, CancellationToken cancellationToken)
    {
        while (true)
        {
            // Lazy 保证同一市场的索引在并发请求下只加载一次
            var lazy = _indexes.GetOrAdd(marketCode, code => new Lazy<Task<ArchiveIndex>>(() => LoadIndexAsync(code)));
            var index = await lazy.Value.WaitAsync(cancellationToken);
            if (!index.IsExpired)
            {
                return index;
            }

            _indexes.TryRemove(new KeyValuePair<MarketCode, Lazy<Task<ArchiveIndex>>>(marketCode, lazy));
        }
    }

    private async Task<ArchiveIndex> LoadIndexAsync(MarketCode marketCode)
    {
        var opts = options.Value;
        var cacheDuration = TimeSpan.FromMinutes(Math.Max(1, opts.IndexCacheMinutes));

        try
        {
            using var scope = serviceScopeFactory.CreateScope();
            var client = scope.ServiceProvider.GetRequiredService<IGithubArchiveClient>();
            var fileNames = await client.GetArchiveFileNamesAsync(marketCode);

            var dates = fileNames
                .Select(TryParseArchiveDate)
                .Where(date => date.HasValue)
                .Select(date => date.Value)
                .Distinct()
                .OrderByDescending(date => date)
                .ToArray();

            logger.LogInformation("成功获取 {MarketCode} 的远端归档索引，共 {Count} 个文件", marketCode, dates.Length);
            return new ArchiveIndex(dates, DateTimeOffset.UtcNow + cacheDuration, IsFallback: false);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("远端仓库中不存在 {MarketCode} 的归档目录", marketCode);
            return new ArchiveIndex([], DateTimeOffset.UtcNow + cacheDuration, IsFallback: false);
        }
        catch (Exception ex)
        {
            // 常见原因：GitHub API 匿名访问限流（60 次/小时）、网络不可达等
            logger.LogWarning(ex, "获取 {MarketCode} 的远端归档索引失败，降级为按日期推算文件名: {Message}", marketCode, ex.Message);
            return new ArchiveIndex(BuildFallbackDates(opts.ArchiveStartDate), DateTimeOffset.UtcNow + _fallbackIndexCacheDuration, IsFallback: true);
        }
    }

    private static DateOnly[] BuildFallbackDates(DateOnly startDate)
    {
        // 归档文件以壁纸开始日期命名，部分时区的“今天”比 UTC 早一天，因此从 UTC 明天开始倒推
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        if (endDate < startDate)
        {
            return [];
        }

        var count = endDate.DayNumber - startDate.DayNumber + 1;
        return Enumerable.Range(0, count).Select(offset => endDate.AddDays(-offset)).ToArray();
    }

    private static DateOnly? TryParseArchiveDate(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(ArchiveFileExtension, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var name = Path.GetFileNameWithoutExtension(fileName);
        return DateOnly.TryParseExact(name, ArchiveFileDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    #endregion

    #region Archive files

    private async Task<RemoteWallpaper> GetWallpaperAsync(MarketCode marketCode, DateOnly date, CancellationToken cancellationToken)
    {
        var fileName = date.ToString(ArchiveFileDateFormat, CultureInfo.InvariantCulture) + ArchiveFileExtension;
        var key = $"{marketCode}/{fileName}";

        if (_wallpapers.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_missingFiles.ContainsKey(key))
        {
            return null;
        }

        await _throttler.WaitAsync(cancellationToken);
        try
        {
            if (_wallpapers.TryGetValue(key, out cached))
            {
                return cached;
            }

            using var scope = serviceScopeFactory.CreateScope();
            var client = scope.ServiceProvider.GetRequiredService<IGithubArchiveClient>();
            var json = await client.GetArchiveFileContentAsync(marketCode, fileName, cancellationToken);

            if (string.IsNullOrWhiteSpace(json))
            {
                // 最近两天的文件可能尚未生成，不做缺失缓存，以便后续重试
                if (date < DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1))
                {
                    _missingFiles.TryAdd(key, 0);
                }

                return null;
            }

            WallpaperInfoStorage storage;
            try
            {
                storage = Json.ToObject<WallpaperInfoStorage>(json);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "远端归档文件格式无效，已跳过: {Key}", key);
                _missingFiles.TryAdd(key, 0);
                return null;
            }

            if (storage is null || storage.ImageResolutions is not { Count: > 0 })
            {
                logger.LogWarning("远端归档文件内容不完整，已跳过: {Key}", key);
                _missingFiles.TryAdd(key, 0);
                return null;
            }

            var id = CreateDeterministicId(key);
            var wallpaper = new RemoteWallpaper(WallpaperMapper.MapToDto(storage, marketCode, id), json);
            _wallpapers[key] = wallpaper;
            _details[id] = json;
            return wallpaper;
        }
        finally
        {
            _throttler.Release();
        }
    }

    /// <summary>
    /// 根据归档路径生成稳定的 Id，保证同一壁纸在多次加载中 Id 一致
    /// </summary>
    private static Guid CreateDeterministicId(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return new Guid(hash.AsSpan(0, 16));
    }

    #endregion

    private sealed record ArchiveIndex(IReadOnlyList<DateOnly> Dates, DateTimeOffset ExpiresAt, bool IsFallback)
    {
        public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    }

    private sealed record RemoteWallpaper(WallpaperInfoDto Dto, string Json);
}
