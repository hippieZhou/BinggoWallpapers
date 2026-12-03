// Copyright (c) hippieZhou. All rights reserved.

using System.Diagnostics;
using BinggoWallpapers.Core.DataAccess;
using BinggoWallpapers.Core.DTOs;
using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Services;
using BinggoWallpapers.Core.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;

namespace BinggoWallpapers.Core.Services.Impl;

/// <summary>
/// 基于本地 SQLite（EF Core）的必应壁纸管理服务实现
/// </summary>
public class ManagementService(
    IServiceScopeFactory serviceScopeFactory,
    IDbContextFactory<ApplicationDbContext> dbContextFactory,
    ILogger<ManagementService> logger) : IManagementService
{
    private readonly ResiliencePipeline _databaseRetryPipeline = ResilienceConfiguration.CreateDatabaseRetryPipeline();

    public async Task RunCollectionAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            logger.LogInformation("开始执行壁纸收集命令...");

            using var scope = serviceScopeFactory.CreateScope();
            var bingWallpaperService = scope.ServiceProvider.GetRequiredService<IBingWallpaperService>();
            var collectedWallpapers = (await bingWallpaperService.CollectAsync(cancellationToken)).ToList();

            if (collectedWallpapers.Count > 0)
            {
                await ProcessCollectedWallpapersAsync(collectedWallpapers, cancellationToken);
            }

            stopwatch.Stop();
            logger.LogInformation("壁纸收集命令执行完成: 总计 {Total}, 耗时 {Duration}ms", collectedWallpapers.Count, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "应用程序运行失败: {Message}", ex.Message);
            throw;
        }
    }

    public async Task<WallpaperInfoDto> GetLatestAsync(MarketInfoDto market, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(market);
        var marketCode = market.Code;
        try
        {
            logger.LogInformation("正在获取 {MarketCode} 的最新壁纸信息", marketCode);
            var entity = await _databaseRetryPipeline.ExecuteAsync(async ct =>
            {
                await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
                return await dbContext.Wallpapers
                    .AsNoTracking()
                    .Where(w => w.MarketCode == marketCode)
                    .OrderByDescending(w => w.ActualDate)
                    .FirstOrDefaultAsync(ct);
            }, cancellationToken);

            if (entity is null)
            {
                logger.LogWarning("未找到 {MarketCode} 的最新壁纸信息", marketCode);
                return null;
            }

            logger.LogInformation("成功获取 {MarketCode} 的最新壁纸信息", marketCode);
            return WallpaperMapper.MapToDto(entity);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "获取 {MarketCode} 最新壁纸信息时发生错误: {Message}", marketCode, ex.Message);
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
            logger.LogInformation("正在获取 {MarketCode} 的壁纸信息，页码: {PageNumber}，页大小: {PageSize}",
                marketCode, pageNumber, pageSize);

            var entities = await _databaseRetryPipeline.ExecuteAsync(async ct =>
            {
                await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
                return await dbContext.Wallpapers
                    .AsNoTracking()
                    .Where(w => w.MarketCode == marketCode)
                    .OrderByDescending(w => w.ActualDate)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync(ct);
            }, cancellationToken);

            logger.LogInformation("成功获取 {MarketCode} 的 {Count} 条壁纸信息", marketCode, entities.Count);
            return entities.Select(WallpaperMapper.MapToDto);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "获取 {MarketCode} 壁纸信息时发生错误: {Message}", marketCode, ex.Message);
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

    public async Task<string> GetMoreDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _databaseRetryPipeline.ExecuteAsync(async ct =>
        {
            await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
            var infoJson = await dbContext.Wallpapers
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => x.InfoJson)
                .FirstOrDefaultAsync(ct);
            return infoJson ?? string.Empty;
        }, cancellationToken);
    }

    private async Task ProcessCollectedWallpapersAsync(
        IReadOnlyCollection<CollectedWallpaperInfo> collectedWallpapers,
        CancellationToken cancellationToken)
    {
        var savedCount = 0;
        var skippedCount = 0;
        var errorCount = 0;

        foreach (var collectedWallpaper in collectedWallpapers)
        {
            try
            {
                if (!TryValidateWallpaperInfo(collectedWallpaper.WallpaperInfo, out var errorMessage))
                {
                    logger.LogWarning("壁纸信息验证失败: {MarketCode} - {Date} - {Error}",
                        collectedWallpaper.MarketCode, collectedWallpaper.CollectionDate.Date, errorMessage);
                    errorCount++;
                    continue;
                }

                var entity = WallpaperMapper.MapToEntity(
                    collectedWallpaper.WallpaperInfo,
                    collectedWallpaper.MarketCode,
                    collectedWallpaper.CollectionDate.DateTime);

                var saved = await _databaseRetryPipeline.ExecuteAsync(async ct =>
                {
                    await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);
                    try
                    {
                        await dbContext.Wallpapers.AddAsync(entity, ct);
                        await dbContext.SaveChangesAsync(ct);
                        return true;
                    }
                    catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
                    {
                        return false;
                    }
                }, cancellationToken);

                if (saved)
                {
                    savedCount++;
                }
                else
                {
                    skippedCount++;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "处理壁纸信息时发生错误: {MarketCode} - {Date}",
                    collectedWallpaper.MarketCode, collectedWallpaper.CollectionDate.Date);
                errorCount++;
            }
        }

        logger.LogInformation("壁纸处理完成: 保存 {Saved} 个, 跳过 {Skipped} 个, 错误 {Error} 个", savedCount, skippedCount, errorCount);
    }

    private static bool TryValidateWallpaperInfo(BingWallpaperInfo wallpaperInfo, out string errorMessage)
    {
        if (wallpaperInfo == null)
        {
            errorMessage = "壁纸信息不能为空";
            return false;
        }

        if (string.IsNullOrWhiteSpace(wallpaperInfo.UrlBase))
        {
            errorMessage = "壁纸URL基础路径不能为空";
            return false;
        }

        if (string.IsNullOrWhiteSpace(wallpaperInfo.Title))
        {
            errorMessage = "壁纸标题不能为空";
            return false;
        }

        if (wallpaperInfo.StartDate == default)
        {
            errorMessage = "壁纸开始日期无效";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        const int SqliteConstraintViolation = 19;
        const int SqliteConstraintUnique = 2067;
        const int SqliteConstraintPrimaryKey = 1555;

        if (ex.InnerException is SqliteException sqliteEx)
        {
            return sqliteEx.SqliteErrorCode == SqliteConstraintViolation ||
                   sqliteEx.SqliteExtendedErrorCode == SqliteConstraintUnique ||
                   sqliteEx.SqliteExtendedErrorCode == SqliteConstraintPrimaryKey;
        }

        var errorMessage = ex.InnerException?.Message ?? ex.Message;
        return errorMessage.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ||
               errorMessage.Contains("PRIMARY KEY must be unique", StringComparison.OrdinalIgnoreCase);
    }
}
