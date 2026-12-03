// Copyright (c) hippieZhou. All rights reserved.

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using BinggoWallpapers.Core.DataAccess;
using BinggoWallpapers.Core.DataAccess.Domains;
using BinggoWallpapers.Core.Helpers;
using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Enums;
using BinggoWallpapers.Core.Http.Models;
using BinggoWallpapers.Core.Http.Network;
using BinggoWallpapers.Core.Http.Options;
using BinggoWallpapers.Core.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;

namespace BinggoWallpapers.Core.Services.Impl;

public sealed class GitHubStorageService(
    IServiceScopeFactory serviceScopeFactory,
    IDbContextFactory<ApplicationDbContext> dbContextFactory,
    IOptions<RemoteArchiveOptions> options,
    ILogger<GitHubStorageService> logger) : IGitHubStorageService
{
    private readonly ResiliencePipeline _databaseRetryPipeline = ResilienceConfiguration.CreateDatabaseRetryPipeline();

    public async Task<int> SyncAsync(
        IProgress<ArchiveSyncProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("开始从 GitHub 仓库同步全部归档数据至本地数据库");
        progress?.Report(new ArchiveSyncProgress(0, 0, 0, string.Empty, "Initializing local database..."));

        await ApplicationDbContextInitializer.InitializeAsync(dbContextFactory);

        using var initScope = serviceScopeFactory.CreateScope();
        var archiveClient = initScope.ServiceProvider.GetRequiredService<IGithubArchiveClient>();
        var markets = HTTPConstants.GetSupportedMarketCodes();
        var marketFiles = new List<(MarketCode Market, IReadOnlyList<string> Files)>(markets.Length);

        progress?.Report(new ArchiveSyncProgress(0, 0, 0, string.Empty, "Fetching archive index from GitHub..."));

        foreach (var market in markets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var files = await archiveClient.GetArchiveFileNamesAsync(market, cancellationToken);
                if (files.Count > 0)
                {
                    marketFiles.Add((market, files));
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogWarning("远端归档中不存在 {Market} 目录，已跳过", market);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "获取 {Market} 远端索引失败，降级为按日期推算归档文件", market);
                var fallbackFiles = BuildFallbackFileNames(options.Value.ArchiveStartDate);
                if (fallbackFiles.Count > 0)
                {
                    marketFiles.Add((market, fallbackFiles));
                }
            }
        }

        var totalFiles = marketFiles.Sum(x => x.Files.Count);
        if (totalFiles == 0)
        {
            progress?.Report(new ArchiveSyncProgress(0, 0, 0, string.Empty, "No archive files found in remote repository."));
            return 0;
        }

        var completedFiles = 0;
        var totalSaved = 0;
        var maxConcurrency = Math.Max(1, options.Value.MaxConcurrentRequests);

        foreach (var (market, files) in marketFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var marketName = market.ToString();
            var entities = new ConcurrentBag<WallpaperEntity>();

            await Parallel.ForEachAsync(
                files,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = maxConcurrency,
                    CancellationToken = cancellationToken
                },
                async (fileName, ct) =>
                {
                    try
                    {
                        using var scope = serviceScopeFactory.CreateScope();
                        var client = scope.ServiceProvider.GetRequiredService<IGithubArchiveClient>();
                        var json = await client.GetArchiveFileContentAsync(market, fileName, ct);
                        if (!string.IsNullOrWhiteSpace(json))
                        {
                            var storage = Json.ToObject<WallpaperInfoStorage>(json);
                            if (storage is not null && !string.IsNullOrWhiteSpace(storage.Hash))
                            {
                                entities.Add(WallpaperMapper.MapToEntity(storage));
                            }
                        }
                    }
                    catch (JsonException ex)
                    {
                        logger.LogWarning(ex, "归档文件 JSON 解析失败，已跳过: {Market}/{File}", marketName, fileName);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "拉取归档文件失败，已跳过: {Market}/{File}", marketName, fileName);
                    }
                    finally
                    {
                        var done = Interlocked.Increment(ref completedFiles);
                        if (done % 5 == 0 || done == totalFiles)
                        {
                            var savedSnapshot = Volatile.Read(ref totalSaved);
                            progress?.Report(new ArchiveSyncProgress(
                                done,
                                totalFiles,
                                savedSnapshot,
                                marketName,
                                $"Syncing {marketName} ({done}/{totalFiles}) · {savedSnapshot} saved"));
                        }
                    }
                });

            if (!entities.IsEmpty)
            {
                var saved = await BulkSaveIfNotExistsAsync(entities, cancellationToken);
                var currentSaved = Interlocked.Add(ref totalSaved, saved);
                progress?.Report(new ArchiveSyncProgress(
                    Volatile.Read(ref completedFiles),
                    totalFiles,
                    currentSaved,
                    marketName,
                    $"Saved {marketName} ({Volatile.Read(ref completedFiles)}/{totalFiles}) · {currentSaved} saved"));
            }
        }

        logger.LogInformation("GitHub 归档数据同步完成: 共处理 {Total} 个文件，新保存 {Saved} 条记录", totalFiles, totalSaved);
        progress?.Report(new ArchiveSyncProgress(
            totalFiles,
            totalFiles,
            totalSaved,
            string.Empty,
            $"Sync completed · {totalSaved} new wallpapers saved ({totalFiles} files scanned)"));

        return totalSaved;
    }

    public async Task RunAsync(
        Action<string> onLoading = null,
        Action onEnded = null,
        Action<Exception> onError = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var progress = onLoading is null
                ? null
                : new Progress<ArchiveSyncProgress>(p => onLoading(p.Message));
            await SyncAsync(progress, cancellationToken);
        }
        catch (Exception ex)
        {
            onError?.Invoke(ex);
            logger.LogError(ex, "获取 GitHub 归档文件异常: {Message}", ex.Message);
        }
        finally
        {
            onEnded?.Invoke();
        }
    }

    private async Task<int> BulkSaveIfNotExistsAsync(
        IEnumerable<WallpaperEntity> entities,
        CancellationToken cancellationToken)
    {
        var distinctWallpapers = entities
            .DistinctBy(w => (w.MarketCode, w.ResolutionCode, w.Hash))
            .ToList();

        if (distinctWallpapers.Count == 0)
        {
            return 0;
        }

        return await _databaseRetryPipeline.ExecuteAsync(async ct =>
        {
            await using var dbContext = await dbContextFactory.CreateDbContextAsync(ct);

            var hashes = distinctWallpapers.Select(w => w.Hash).Distinct().ToList();
            var existingKeys = await dbContext.Wallpapers
                .AsNoTracking()
                .Where(w => hashes.Contains(w.Hash))
                .Select(w => new { w.MarketCode, w.ResolutionCode, w.Hash })
                .ToListAsync(ct);

            var existingSet = existingKeys
                .Select(k => (k.MarketCode, k.ResolutionCode, k.Hash))
                .ToHashSet();

            var newWallpapers = distinctWallpapers
                .Where(w => !existingSet.Contains((w.MarketCode, w.ResolutionCode, w.Hash)))
                .ToList();

            if (newWallpapers.Count == 0)
            {
                return 0;
            }

            try
            {
                await dbContext.Wallpapers.AddRangeAsync(newWallpapers, ct);
                await dbContext.SaveChangesAsync(ct);
                return newWallpapers.Count;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                dbContext.ChangeTracker.Clear();
                var addedCount = 0;
                foreach (var wallpaper in newWallpapers)
                {
                    try
                    {
                        dbContext.Wallpapers.Add(wallpaper);
                        await dbContext.SaveChangesAsync(ct);
                        addedCount++;
                    }
                    catch (DbUpdateException innerEx) when (IsUniqueConstraintViolation(innerEx))
                    {
                        dbContext.Entry(wallpaper).State = EntityState.Detached;
                    }
                }

                return addedCount;
            }
        }, cancellationToken);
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

    private static IReadOnlyList<string> BuildFallbackFileNames(DateOnly startDate)
    {
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        if (endDate < startDate)
        {
            return [];
        }

        var count = endDate.DayNumber - startDate.DayNumber + 1;
        return Enumerable.Range(0, count)
            .Select(offset => endDate.AddDays(-offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json")
            .ToArray();
    }
}
