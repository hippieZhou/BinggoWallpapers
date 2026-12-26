// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using BinggoWallpapers.Models.Enums;
using BinggoWallpapers.Configuration;
using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Infrastructure.Network;
using BinggoWallpapers.Models;
using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Services.Contracts;

namespace BinggoWallpapers.Services.Impl;

/// <summary>
/// 基于远端静态归档（{BaseUrl}/archive/{marketCode}/index.json 与 {yyyy-MM-dd}.json）的壁纸管理服务实现。
/// </summary>
public sealed class RemoteManagementService(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<RemoteArchiveOptions> options,
    ILogger<RemoteManagementService> logger) : IManagementService, IDisposable
{
    private const string ArchiveFileDateFormat = "yyyy-MM-dd";
    private const string ArchiveFileExtension = ".json";
    private const int LatestLookupLimit = 7;

    private readonly ConcurrentDictionary<MarketCode, Lazy<Task<ArchiveIndex>>> _indexes = new();
    private readonly ConcurrentDictionary<string, RemoteWallpaper> _wallpapers = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _missingFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, string> _details = new();
    private readonly SemaphoreSlim _throttler = new(Math.Max(1, options.Value.MaxConcurrentRequests));

    public Task RunCollectionAsync(CancellationToken cancellationToken = default)
    {
        _indexes.Clear();
        _wallpapers.Clear();
        _details.Clear();
        _missingFiles.Clear();
        logger.LogInformation("已清除远端归档缓存，后续查询将重新获取最新数据");
        return Task.CompletedTask;
    }

    public async Task<WallpaperInfoDto> GetLatestAsync(MarketInfoDto market, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(market);

        var marketCode = market.Code;
        var index = await GetIndexAsync(marketCode, cancellationToken);

        foreach (var date in index.Dates.Take(LatestLookupLimit))
        {
            var wallpaper = await GetWallpaperAsync(marketCode, date, cancellationToken);
            if (wallpaper is not null)
            {
                return wallpaper.Dto;
            }
        }

        logger.LogWarning("远端归档中未找到 {MarketCode} 的最新壁纸信息", marketCode);
        return null;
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
        var index = await GetIndexAsync(marketCode, cancellationToken);
        var skip = (long)(pageNumber - 1) * pageSize;
        if (skip >= index.Dates.Count)
        {
            return [];
        }

        var dates = index.Dates.Skip((int)skip).Take(pageSize);
        var wallpapers = await Task.WhenAll(dates.Select(date => GetWallpaperAsync(marketCode, date, cancellationToken)));
        return wallpapers.Where(w => w is not null).Select(w => w.Dto).ToArray();
    }

    public Task<IEnumerable<MarketInfoDto>> GetSupportedMarketCodesAsync(CancellationToken cancellationToken = default)
    {
        var marketCodes = HTTPConstants.GetSupportedMarketCodes();
        return Task.FromResult<IEnumerable<MarketInfoDto>>(marketCodes.Select(WallpaperMapper.MapToMarketDto).ToArray());
    }

    public Task<IEnumerable<ResolutionInfoDto>> GetSupportedResolutionsAsync(CancellationToken cancellationToken = default)
    {
        var resolutionCodes = HTTPConstants.GetSupportedResolutions();
        return Task.FromResult<IEnumerable<ResolutionInfoDto>>(resolutionCodes.Select(WallpaperMapper.MapToResolutionDto).ToArray());
    }

    public Task<string> GetMoreDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_details.TryGetValue(id, out var json) ? json : string.Empty);
    }

    public void Dispose() => _throttler.Dispose();

    #region Archive index

    private async Task<ArchiveIndex> GetIndexAsync(MarketCode marketCode, CancellationToken cancellationToken)
    {
        while (true)
        {
            var lazy = _indexes.GetOrAdd(marketCode, code => new Lazy<Task<ArchiveIndex>>(() => LoadIndexAsync(code)));
            ArchiveIndex index;
            try
            {
                index = await lazy.Value.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                // 仅在底层加载任务失败时清理缓存项，避免单个调用方取消影响其他并发调用方
                _indexes.TryRemove(new KeyValuePair<MarketCode, Lazy<Task<ArchiveIndex>>>(marketCode, lazy));
                throw;
            }

            if (!index.IsExpired)
            {
                return index;
            }

            _indexes.TryRemove(new KeyValuePair<MarketCode, Lazy<Task<ArchiveIndex>>>(marketCode, lazy));
        }
    }

    private async Task<ArchiveIndex> LoadIndexAsync(MarketCode marketCode)
    {
        var cacheDuration = TimeSpan.FromMinutes(Math.Max(1, options.Value.IndexCacheMinutes));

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
            return new ArchiveIndex(dates, DateTimeOffset.UtcNow + cacheDuration);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("远端归档中不存在 {MarketCode} 的索引文件", marketCode);
            return new ArchiveIndex([], DateTimeOffset.UtcNow + cacheDuration);
        }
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

    private static Guid CreateDeterministicId(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return new Guid(hash.AsSpan(0, 16));
    }

    #endregion

    private sealed record ArchiveIndex(IReadOnlyList<DateOnly> Dates, DateTimeOffset ExpiresAt)
    {
        public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    }

    private sealed record RemoteWallpaper(WallpaperInfoDto Dto, string Json);
}
